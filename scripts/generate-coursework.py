#!/usr/bin/env python3
"""Generate the editable Russian coursework note from ChildProduct source.

Dependencies: python-docx and resvg-py (or pre-rendered PNGs in docs/coursework-diagrams).
Run: python scripts/generate-coursework.py [--toc-map path] [--pages N] [--output path]
The original sample is never modified. The SVGs remain editable as source and are embedded
as SVG alternatives alongside PNG fallbacks in the DOCX.
"""
from __future__ import annotations

import argparse
import json
import hashlib
import re
import subprocess
import sys
import tempfile
from io import BytesIO
from pathlib import Path

from docx import Document
from docx.enum.section import WD_ORIENT, WD_SECTION_START
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_TAB_ALIGNMENT, WD_TAB_LEADER
from docx.oxml import OxmlElement
from docx.oxml.ns import qn, nsmap
from docx.opc.packuri import PackURI
from docx.opc.part import Part
from docx.opc.constants import RELATIONSHIP_TYPE as RT
from docx.shared import Cm, Pt, RGBColor

ROOT = Path(__file__).resolve().parent.parent
DIAGRAMS = ROOT / 'docs' / 'coursework-diagrams'
import coursework_ch1 as ch1
import coursework_ch2 as ch2
import coursework_ch3 as ch3
import coursework_front_back as fb

FONT = 'Times New Roman'
MONO = 'DejaVu Sans Mono'
DARK = '24475F'
nsmap['asvg']='http://schemas.microsoft.com/office/drawing/2016/SVG/main'

def anchor_for(key):
    slug=re.sub(r'[^A-Za-z0-9_]','_',key)[:24].strip('_')
    return 'course_'+slug+'_'+hashlib.md5(key.encode()).hexdigest()[:6]


def el(name, attrs=None, text=None):
    node = OxmlElement(name)
    for k, v in (attrs or {}).items(): node.set(qn(k) if ':' in k else k, str(v))
    if text is not None: node.text = text
    return node


def font(run, name=FONT, size=14, bold=False, italic=False, color=None):
    run.font.name = name
    run.font.size = Pt(size)
    run.font.bold = bold
    run.font.italic = italic
    if color: run.font.color.rgb = RGBColor.from_string(color)
    rpr = run._element.get_or_add_rPr()
    fonts = rpr.find(qn('w:rFonts'))
    if fonts is None: fonts = el('w:rFonts'); rpr.insert(0, fonts)
    for key in ('ascii','hAnsi','eastAsia','cs'): fonts.set(qn('w:'+key),name)
    lang = el('w:lang', {'w:val':'ru-RU','w:eastAsia':'ru-RU'})
    rpr.append(lang)
    return run


def style(doc, name, size, bold=False, italic=False, alignment=None, before=0, after=0, line=1.5, indent=0, keep=False, color=None):
    try: st = doc.styles[name]
    except KeyError: st = doc.styles.add_style(name, WD_STYLE_TYPE.PARAGRAPH)
    st.font.name = FONT; st.font.size = Pt(size); st.font.bold = bold; st.font.italic = italic
    if color: st.font.color.rgb = RGBColor.from_string(color)
    pf = st.paragraph_format
    pf.line_spacing = line; pf.space_before = Pt(before); pf.space_after = Pt(after); pf.first_line_indent = Cm(indent)
    pf.keep_with_next = keep; pf.widow_control = True
    if alignment is not None: pf.alignment = alignment
    return st


def set_margins(section, landscape=False):
    section.orientation = WD_ORIENT.LANDSCAPE if landscape else WD_ORIENT.PORTRAIT
    section.page_width = Cm(29.7 if landscape else 21)
    section.page_height = Cm(21 if landscape else 29.7)
    section.left_margin = Cm(2 if landscape else 3)
    section.right_margin = Cm(2 if landscape else 1.5)
    section.top_margin = Cm(3 if landscape else 2)
    section.bottom_margin = Cm(1.5 if landscape else 2)
    section.header_distance = Cm(1.0); section.footer_distance = Cm(1.0)


def no_number(section):
    for node in list(section._sectPr):
        if node.tag == qn('w:pgNumType'): section._sectPr.remove(node)


def set_start(section, n):
    no_number(section); section._sectPr.append(el('w:pgNumType',{'w:start':n}))


def footer(section):
    section.footer.is_linked_to_previous = False
    p = section.footer.paragraphs[0]; p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.first_line_indent = Cm(0); p.paragraph_format.line_spacing = 1
    r = p.add_run(); font(r,size=12)
    r._r.append(el('w:fldChar',{'w:fldCharType':'begin'}))
    r._r.append(el('w:instrText',{'xml:space':'preserve'},' PAGE '))
    r._r.append(el('w:fldChar',{'w:fldCharType':'separate'}))
    r._r.append(el('w:t',text='3'))
    r._r.append(el('w:fldChar',{'w:fldCharType':'end'}))


def bookmark(p, name, ident):
    start = el('w:bookmarkStart',{'w:id':ident,'w:name':name})
    end = el('w:bookmarkEnd',{'w:id':ident})
    p._p.insert(0,start); p._p.append(end)


def link(p, title, anchor):
    hyperlink = el('w:hyperlink',{'w:anchor':anchor,'w:history':'1'})
    r = el('w:r'); rp = el('w:rPr'); rp.append(el('w:rFonts',{'w:ascii':FONT,'w:hAnsi':FONT})); rp.append(el('w:sz',{'w:val':'26'})); r.append(rp); r.append(el('w:t',text=title)); hyperlink.append(r); p._p.append(hyperlink)


def field(p, instruction, value, begin=True, size=13):
    r = p.add_run(); font(r,size=size)
    if begin: r._r.append(el('w:fldChar',{'w:fldCharType':'begin'})); r._r.append(el('w:instrText',{'xml:space':'preserve'},instruction)); r._r.append(el('w:fldChar',{'w:fldCharType':'separate'}))
    if value is not None: r._r.append(el('w:t',text=str(value)))
    if not begin: r._r.append(el('w:fldChar',{'w:fldCharType':'end'}))


def svg_part(doc, svg):
    name = f'/word/media/coursework_{svg.stem}.svg'
    part = Part(PackURI(name),'image/svg+xml',svg.read_bytes(),doc.part.package)
    return doc.part.relate_to(part,RT.IMAGE)


def add_svg_fallback(picture, rid):
    blip = picture._inline.graphic.graphicData.pic.blipFill.blip
    extlst = blip.find(qn('a:extLst'))
    if extlst is None: extlst = el('a:extLst'); blip.append(extlst)
    ext = el('a:ext',{'uri':'{96DAC541-7B7A-43D3-8B79-37D633B846F1}'})
    svg = el('asvg:svgBlip',{'r:embed':rid}); ext.append(svg); extlst.append(ext)


def raster(svg):
    try:
        import resvg_py
        return resvg_py.svg_to_bytes(svg_path=str(svg),width=1800,font_dirs=['/usr/share/fonts/truetype/dejavu'])
    except (ImportError, ValueError):
        png = svg.with_suffix('.png')
        if png.exists(): return png.read_bytes()
        raise RuntimeError('Установите resvg-py или подготовьте PNG для '+svg.name)


def source_fragment(path, kind, start, end):
    text = (ROOT/path).read_text(encoding='utf-8')
    lines = text.splitlines(); idx = next(i for i,l in enumerate(lines) if start in l)
    if kind == 'sql':
        if start.startswith('CREATE TABLE'):
            stop = next(i for i in range(idx,len(lines)) if lines[i].strip()==');')
        else: stop = next(i for i in range(idx,len(lines)) if end in lines[i])
    else:
        if '{' not in lines[idx] and lines[idx].rstrip().endswith(';'): stop=idx
        else:
            depth=0; opened=False; stop=idx
            for i in range(idx,len(lines)):
                # Count delimiters; interpolated string braces are balanced in these selected methods.
                depth += lines[i].count('{')-lines[i].count('}')
                if '{' in lines[i]: opened=True
                if opened and depth==0: stop=i; break
    return '\n'.join(lines[idx:stop+1]), idx+1, stop+1


class Builder:
    def __init__(self, toc_map, pages):
        self.doc=Document(); self.entries=[]; self.bookmarks={}; self.next_id=1; self.toc_map=toc_map; self.pages=pages
        self.figures=0; self.tables=0; self.sources=16
        all_events=fb.intro()+ch1.content()+ch2.content()+ch3.content()+fb.conclusion()+fb.bibliography()+fb.appendix_a()+fb.appendix_b()+fb.appendix_c()
        self.total_figures=sum(e[0]=='figure' for e in all_events); self.total_tables=sum(e[0]=='table' for e in all_events)
        self.setup()

    def setup(self):
        d=self.doc
        d.core_properties.title='Сетевая программная система управления комплексным продуктом «Детский» в банке'
        d.core_properties.subject='Пояснительная записка к курсовому проекту по дисциплине «Программирование сетевых приложений»'
        d.core_properties.author=''; d.core_properties.keywords='Детский, банк, C#, .NET 8, WinForms, SQL Server, KPI, клиенты'
        d.core_properties.comments='Учебная пояснительная записка; интерфейсы — авторские схемы, не скриншоты.'
        normal=style(d,'Normal',14,after=4,line=1.5,indent=1.25); normal.font.name=FONT
        style(d,'Heading 1',16,True,alignment=WD_ALIGN_PARAGRAPH.CENTER,before=0,after=14,line=1.15,keep=True)
        style(d,'Heading 2',14,True,before=10,after=7,line=1.15,keep=True)
        style(d,'Heading 3',14,True,before=8,after=6,line=1.15,keep=True)
        style(d,'TOC Heading',16,True,alignment=WD_ALIGN_PARAGRAPH.CENTER,before=0,after=15,line=1.15,keep=True)
        style(d,'TOC 1',13,True,after=3,line=1.1)
        style(d,'TOC 2',13,after=2,line=1.05,indent=0)
        style(d,'TOC 3',13,after=2,line=1.05,indent=0)
        style(d,'Caption',12,alignment=WD_ALIGN_PARAGRAPH.CENTER,before=4,after=8,line=1.05)
        style(d,'Table Text',11.5,after=0,line=1.0)
        style(d,'Table Header',11.5,True,alignment=WD_ALIGN_PARAGRAPH.CENTER,after=0,line=1.0)
        style(d,'Code',9,after=4,line=1.0); d.styles['Code'].font.name=MONO
        style(d,'Code Label',10,italic=True,before=8,after=3,line=1.05,keep=True)
        style(d,'Bibliography',13,after=5,line=1.15,indent=0)
        style(d,'Title Custom',18,True,alignment=WD_ALIGN_PARAGRAPH.CENTER,after=12,line=1.15)
        style(d,'Front',14,alignment=WD_ALIGN_PARAGRAPH.CENTER,after=5,line=1.2)
        style(d,'Front Left',14,after=5,line=1.2)
        set_margins(d.sections[0])
        settings=d.settings.element
        for name in ('w:updateFields','w:doNotHyphenateCaps'):
            old=settings.find(qn(name));
            if old is not None: settings.remove(old)
        settings.append(el('w:updateFields',{'w:val':'false'}))
        settings.append(el('w:doNotHyphenateCaps'))

    def p(self,text='',style_name='Normal', align=None, before=None, after=None):
        p=self.doc.add_paragraph(style=style_name)
        if text: p.add_run(text)
        if align is not None: p.alignment=align
        if before is not None: p.paragraph_format.space_before=Pt(before)
        if after is not None: p.paragraph_format.space_after=Pt(after)
        return p

    def heading(self,text,level=1,key=None,toc=True,page_break=False):
        p=self.p(text,'Heading '+str(level)); p.paragraph_format.page_break_before=page_break
        if key is None: key='h_'+str(self.next_id)
        if toc:
            anchor=anchor_for(key)
            self.bookmarks[key]=anchor; bookmark(p,anchor,self.next_id); self.next_id+=1
            self.entries.append((text,level,anchor,key))
        return p

    def break_page(self):
        p=self.p(); p.paragraph_format.space_after=Pt(0); p.paragraph_format.space_before=Pt(0); p.paragraph_format.line_spacing=1; p.add_run().add_break(WD_BREAK.PAGE)

    def section(self, landscape=False, numbered=False):
        sec=self.doc.add_section(WD_SECTION_START.NEW_PAGE); set_margins(sec,landscape); no_number(sec)
        sec.footer.is_linked_to_previous=not numbered
        if numbered: set_start(sec,3); footer(sec)
        return sec

    def front(self):
        for text in ['МИНИСТЕРСТВО ОБРАЗОВАНИЯ РЕСПУБЛИКИ БЕЛАРУСЬ','УЧРЕЖДЕНИЕ ОБРАЗОВАНИЯ','«ПОЛЕССКИЙ ГОСУДАРСТВЕННЫЙ УНИВЕРСИТЕТ»']:
            p=self.p(text,'Front'); p.runs[0].bold=True
        self.p('', 'Front',after=14)
        for text in ['Факультет инженерный','Кафедра информационных технологий и интеллектуальных систем','Специальность «Информационные системы и технологии»','Специализация «Информационные технологии финансово-кредитной системы»']:
            self.p(text,'Front')
        self.p('', 'Front',after=20)
        self.p('Дата регистрации: [указать дату]','Front',after=30)
        self.p('КУРСОВОЙ ПРОЕКТ','Title Custom',after=16)
        self.p('по дисциплине «Программирование сетевых приложений»','Front',after=16)
        self.p('Тема: «Сетевая программная система управления комплексным продуктом „Детский“ в банке»','Title Custom',after=24)
        self.p('Пояснительная записка','Front',after=25)
        self.p('Студент: [ФИО студента], группа [номер группы]','Front Left',after=4)
        self.p('Руководитель: [ФИО руководителя], [учёная степень, звание]','Front Left',after=4)
        self.p('ПИНСК 2026','Front',before=14)
        self.break_page()
        for text in ['МИНИСТЕРСТВО ОБРАЗОВАНИЯ РЕСПУБЛИКИ БЕЛАРУСЬ','УЧРЕЖДЕНИЕ ОБРАЗОВАНИЯ','«ПОЛЕССКИЙ ГОСУДАРСТВЕННЫЙ УНИВЕРСИТЕТ»']:
            p=self.p(text,'Front'); p.runs[0].bold=True
        self.p('ЗАДАНИЕ','Title Custom',before=18,after=14)
        self.p('для выполнения курсовой работы','Front',after=14)
        self.p('Студенту: [ФИО студента], группа [номер группы]','Front Left')
        self.p('Тема проекта: «Сетевая программная система управления комплексным продуктом „Детский“ в банке»','Front Left')
        self.p('Срок сдачи законченного проекта: [дата]','Front Left')
        self.p('Исходные данные: исходный код ChildProduct, SQL-скрипты, описание комплекса «Детский» Беларусбанка, учебные требования к сетевому приложению.','Front Left')
        self.p('Перечень подлежащих обработке вопросов: анализ предметной области и аналогов; функциональные требования; архитектура; база данных; алгоритмы; интерфейсы; тестирование; руководство пользователя.','Front Left')
        self.p('Графический материал: контекстная модель, диаграммы деятельности, вариантов использования, размещения, последовательности, классов и физическая модель БД.','Front Left')
        self.p('Календарный график: 1) анализ и постановка задачи — [даты]; 2) проектирование — [даты]; 3) реализация — [даты]; 4) тестирование — [даты]; 5) оформление — [даты].','Front Left')
        self.p('Дата выдачи задания: [дата]','Front Left',after=18)
        self.p('Руководитель: ____________________  [ФИО, учёная степень, звание]','Front Left')
        self.p('Задание принял к исполнению: ____________________  [ФИО студента]','Front Left')
        self.section(numbered=True)

    def abstract(self):
        self.p('РЕФЕРАТ','TOC Heading')
        self.p(f'Пояснительная записка: {self.pages if self.pages else "00"} с., {self.total_figures} рис., {self.total_tables} табл., 3 прил., 16 источников.','Normal')
        self.p('Объект исследования — процессы управления комплексным банковским продуктом «Детский». Предмет исследования — автоматизация учёта клиентов и связей, подключений услуг, подарков, инициатив, задач, рисков и KPI. Цель работы — разработка сетевой программной системы с единым хранилищем, разграничением доступа и отчётностью.','Normal')
        self.p('В первой главе рассмотрены четыре программных аналога и сформулированы требования. Во второй главе построены модели предметной области, архитектура, диаграммы деятельности, вариантов использования, последовательности и классов; спроектированы 21 таблица и 26 дополнительных индексов. В третьей главе описаны инструменты, настройка БД, результаты проверок и руководство пользователя.','Normal')
        self.p('Реализованы клиентские данные и связи, вклад, карточка, страхование и подарок, статусы, аудит, KPI и CSV-экспорт. Сборка завершилась без предупреждений и ошибок; 147 автономных проверок прошли. SQL Server/SSMS и Windows GUI в текущей среде отсутствуют, поэтому интеграционные и визуальные проверки обозначены как планируемые. Интерфейсные иллюстрации — авторские схемы по коду, не скриншоты.','Normal')
        self.p('Ключевые слова: комплексный банковский продукт, «Детский», клиент-серверная система, Windows Forms, ASP.NET Core, SQL Server, клиенты, законный представитель, подключение услуг, подарки, KPI, CSV.','Normal')
        self.break_page()

    def toc(self):
        self.p('СОДЕРЖАНИЕ','TOC Heading')
        # The field and hyperlinks are editable; cached numbers are populated from layout bookmarks.
        split=31
        for i,(text,level,anchor,key) in enumerate(self.entries):
            if i==split:
                self.break_page(); self.p('СОДЕРЖАНИЕ (продолжение)','TOC Heading')
            p=self.p('',f'TOC {level}')
            p.paragraph_format.left_indent=Cm(0 if level==1 else 0.6 if level==2 else 1.2)
            p.paragraph_format.first_line_indent=Cm(0)
            p.paragraph_format.tab_stops.add_tab_stop(Cm(16.3 if level==1 else 15.7 if level==2 else 15.1),WD_TAB_ALIGNMENT.RIGHT,WD_TAB_LEADER.DOTS)
            if i==0: field(p,' TOC \\o "1-3" \\h \\z \\u ',None,True)
            link(p,text,anchor); r=p.add_run('\t'+str(self.toc_map.get(key,'—'))); font(r,size=13,bold=level==1)
            if i==len(self.entries)-1: field(p,'',None,False)
        self.break_page()

    def figure(self, number, caption, slug, width):
        self.figures+=1
        svg=DIAGRAMS/(slug+'.svg')
        if not svg.exists(): subprocess.run([sys.executable,str(ROOT/'scripts/generate-coursework-diagrams.py')],check=True)
        p=self.p('', 'Normal',align=WD_ALIGN_PARAGRAPH.CENTER)
        p.paragraph_format.first_line_indent=Cm(0); p.paragraph_format.space_before=Pt(4); p.paragraph_format.space_after=Pt(0); p.paragraph_format.keep_with_next=True; p.paragraph_format.keep_together=True; p.paragraph_format.line_spacing=1
        if number=='Б.2': p.paragraph_format.page_break_before=True
        pic=p.add_run().add_picture(BytesIO(raster(svg)),width=Cm(width))
        add_svg_fallback(pic,svg_part(self.doc,svg))
        p=self.p(f'Рисунок {number} — {caption}','Caption'); p.paragraph_format.keep_with_next=False; p.paragraph_format.keep_together=True

    def table(self, number, caption, headers, rows):
        self.tables+=1
        p=self.p(f'Таблица {number} — {caption}','Caption',align=WD_ALIGN_PARAGRAPH.LEFT); p.paragraph_format.keep_with_next=True
        table=self.doc.add_table(rows=1,cols=len(headers)); table.alignment=WD_TABLE_ALIGNMENT.CENTER; table.autofit=False
        table.style='Table Grid'
        total=16.2
        # Keep the first column reasonably wide; allow dense comparison tables to fit.
        widths=[total*0.25]+[total*0.75/(len(headers)-1)]*(len(headers)-1) if len(headers)>2 else [total*0.30,total*0.70]
        if number=='1.1': widths=[4.0,2.3,2.3,2.3,2.1,3.2]
        if number=='А.1': widths=[total*0.27]+[total*0.73/(len(headers)-1)]*(len(headers)-1)
        if number in ('2.6','2.7','2.8'): widths=[total*0.28,total*0.18,total*0.22,total*0.32]
        if number in ('3.2','3.3','3.4','3.5','3.6'): widths=[total*0.28,total*0.42,total*0.30]
        for i,w in enumerate(widths): table.columns[i].width=Cm(w)
        for i,h in enumerate(headers): table.rows[0].cells[i].text=h
        for row in rows:
            cells=table.add_row().cells
            for i,value in enumerate(row): cells[i].text=str(value)
        for ri,row in enumerate(table.rows):
            trpr=row._tr.get_or_add_trPr(); trpr.append(el('w:cantSplit'))
            if ri==0: trpr.append(el('w:tblHeader',{'w:val':'true'}))
            for ci,cell in enumerate(row.cells):
                cell.width=Cm(widths[ci]); cell.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
                tcpr=cell._tc.get_or_add_tcPr(); tcpr.append(el('w:shd',{'w:fill':'E7EFF3' if ri==0 else 'FFFFFF'})); margins=el('w:tcMar')
                for side in ('top','left','bottom','right'):
                    value='45' if number=='1.1' and side in ('top','bottom') else '65'
                    margins.append(el('w:'+side,{'w:w':value,'w:type':'dxa'}))
                tcpr.append(margins)
                for p in cell.paragraphs:
                    p.style='Table Header' if ri==0 else 'Table Text'; p.paragraph_format.first_line_indent=Cm(0); p.paragraph_format.keep_with_next=False
                    for run in p.runs: font(run,size=11.5,bold=ri==0)
        self.p('',after=2).paragraph_format.line_spacing=0.3

    def source(self,path,kind,start,end):
        text,first,last=source_fragment(path,kind,start,end)
        self.p(f'{path} (строки {first}–{last})','Code Label')
        p=self.p('', 'Code'); p.paragraph_format.keep_together=False; p.paragraph_format.first_line_indent=Cm(0)
        r=p.add_run(text); font(r,MONO,9)

    def event(self,event):
        kind,*v=event
        if kind=='chapter': self.heading(f'{v[0]} {v[1]}',1,key=v[0],page_break=True)
        elif kind=='heading': self.heading(v[0],1,key=v[0],page_break=True)
        elif kind=='h2': self.heading(f'{v[0]} {v[1]}',2,key=v[0])
        elif kind=='h3': self.heading(f'{v[0]} {v[1]}',3,key=v[0])
        elif kind=='appendix': self.heading(f'ПРИЛОЖЕНИЕ {v[0]} — {v[1]}',1,key='app_'+v[0],page_break=True)
        elif kind=='sub': self.heading(f'{v[0]} {v[1]}',2,key='sub_'+v[0])
        elif kind=='p': self.p(v[0])
        elif kind=='pkeep':
            p=self.p(v[0]); p.paragraph_format.keep_together=True
            if len(v)>1: p.paragraph_format.keep_with_next=v[1]
        elif kind=='figure': self.figure(*v)
        elif kind=='table': self.table(*v)
        elif kind=='source': self.source(*v)
        elif kind=='bib':
            p=self.p('', 'Bibliography'); p.paragraph_format.left_indent=Cm(0.8); p.paragraph_format.first_line_indent=Cm(-0.8); p.add_run(v[0]+'. '+v[1])
        elif kind=='section': self.section(landscape=v[0]=='landscape')
        else: raise ValueError(kind)

    def build(self, output, chunk=None, dummy=False):
        # Discover headings before emitting the TOC, so all entries are available and stable.
        all_events=fb.intro()+ch1.content()+ch2.content()+ch3.content()+fb.conclusion()+fb.bibliography()+fb.appendix_a()+fb.appendix_b()+fb.appendix_c()
        for event in all_events:
            kind,*v=event
            if kind=='chapter': self.entries.append((f'{v[0]} {v[1]}',1,anchor_for(v[0]),v[0]))
            elif kind=='heading': self.entries.append((v[0],1,anchor_for(v[0]),v[0]))
            elif kind in ('h2','h3'): self.entries.append((f'{v[0]} {v[1]}',2 if kind=='h2' else 3,anchor_for(v[0]),v[0]))
            elif kind=='appendix': self.entries.append((f'ПРИЛОЖЕНИЕ {v[0]} — {v[1]}',1,anchor_for('app_'+v[0]),'app_'+v[0]))
            elif kind=='sub': self.entries.append((f'{v[0]} {v[1]}',2,anchor_for('sub_'+v[0]),'sub_'+v[0]))
        if chunk=='front':
            self.front(); self.abstract(); self.toc(); self.entries=[]
            for event in fb.intro(): self.event(event)
        elif chunk in ('1','2','2a','2b','2c','3','3a','3b','back','a','b','c'):
            self.entries=[]
            if dummy: self.p('Проверка макета','Normal'); self.break_page()
            if chunk=='b': set_margins(self.doc.sections[0],True)
            if chunk in ('1','2','2a','2b','2c','3','3a','3b','back','a','b','c'): footer(self.doc.sections[0]); set_start(self.doc.sections[0],1)
            chunks={'1':ch1.content(),'2':ch2.content(),'3':ch3.content(),'back':fb.conclusion()+fb.bibliography(),'a':fb.appendix_a(),'b':fb.appendix_b(),'c':fb.appendix_c()}
            if chunk=='2a': chunks[chunk]=ch2.content()[:next(i for i,e in enumerate(ch2.content()) if e[0]=='h2' and e[1]=='2.6')]
            if chunk=='2b':
                start=next(i for i,e in enumerate(ch2.content()) if e[0]=='h2' and e[1]=='2.6'); end=next(i for i,e in enumerate(ch2.content()) if e[0]=='h2' and e[1]=='2.7'); chunks[chunk]=ch2.content()[start:end]
            if chunk=='2c': chunks[chunk]=ch2.content()[next(i for i,e in enumerate(ch2.content()) if e[0]=='h2' and e[1]=='2.7'):]
            if chunk=='3a': chunks[chunk]=ch3.content()[:next(i for i,e in enumerate(ch3.content()) if e[0]=='h3' and e[1]=='3.4.4')]
            if chunk=='3b': chunks[chunk]=ch3.content()[next(i for i,e in enumerate(ch3.content()) if e[0]=='h3' and e[1]=='3.4.3'):]
            for event in chunks[chunk]:
                if chunk=='b' and event[0]=='table': self.section(landscape=False)
                self.event(event)
        else:
            self.front(); self.abstract(); self.toc(); self.entries=[]
            for event in fb.intro()+ch1.content()+ch2.content()+ch3.content()+fb.conclusion()+fb.bibliography()+fb.appendix_a(): self.event(event)
            self.section(landscape=True)
            for event in fb.appendix_b():
                if event[0]=='table': self.section(landscape=False)
                self.event(event)
            for event in fb.appendix_c(): self.event(event)
        # Update abstract counts from actual emitted events, not from a stale sample.
        for p in self.doc.paragraphs:
            if p.text.startswith('Пояснительная записка: '):
                p.clear(); p.add_run('Пояснительная записка: ')
                field(p,' NUMPAGES ',str(self.pages if self.pages else '00'),True,14); field(p,'',None,False,14)
                p.add_run(f' с., {self.total_figures} рис., {self.total_tables} табл., 3 прил., {self.sources} источников.')
        output.parent.mkdir(parents=True,exist_ok=True); self.doc.save(output)
        return self.entries


def main():
    parser=argparse.ArgumentParser(); parser.add_argument('--toc-map'); parser.add_argument('--pages',type=int); parser.add_argument('--output',default=str(ROOT/'docs/coursework.docx')); parser.add_argument('--chunk',choices=['front','1','2','2a','2b','2c','3','3a','3b','back','a','b','c']); parser.add_argument('--dummy',action='store_true'); args=parser.parse_args()
    map_path=Path(args.toc_map) if args.toc_map else ROOT/'scripts/coursework-toc.json'
    toc=json.loads(map_path.read_text(encoding='utf-8')) if map_path.exists() else {}
    b=Builder(toc,args.pages or toc.get('__pages__')); b.build(Path(args.output),args.chunk,args.dummy); print(f'Generated {args.output}: {b.figures} figures, {b.tables} tables; {len(b.entries)} headings.')

if __name__=='__main__': main()
