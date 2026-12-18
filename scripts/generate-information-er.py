#!/usr/bin/env python3
"""Generate the simplified Chen ER diagram; does not connect to SQL Server."""
from pathlib import Path
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'docs' / 'database-models'
OUT.mkdir(parents=True, exist_ok=True)
parts = ['''<svg xmlns="http://www.w3.org/2000/svg" width="2000" height="1050" viewBox="0 0 2000 1050">
<rect width="2000" height="1050" fill="white"/>
<style>text{font-family:Arial,'DejaVu Sans',sans-serif;fill:#161616}.entity{fill:#fff;stroke:#222;stroke-width:2.5}.diamond,.attribute{fill:#fff;stroke:#444;stroke-width:2}.line{fill:none;stroke:#444;stroke-width:2.2}.label{font-size:18px}.entity-label{font-size:20px;font-weight:bold}.attr-label{font-size:18px}.card{font-size:21px;font-weight:bold}.note{font-size:18px;fill:#454545}</style>''']

def text(x, y, value, cls='label'):
    parts.append(f'<text x="{x}" y="{y}" text-anchor="middle" dominant-baseline="middle" class="{cls}">{escape(value)}</text>')

def line(points):
    parts.append(f'<polyline points="{points}" class="line"/>')

def entity(x, y, label):
    parts.append(f'<rect x="{x-120}" y="{y-34}" width="240" height="68" rx="2" class="entity"/>')
    text(x, y, label, 'label' if len(label)>18 else 'entity-label')

def diamond(x, y, label):
    parts.append(f'<polygon points="{x},{y-43} {x+90},{y} {x},{y+43} {x-90},{y}" class="diamond"/>')
    text(x, y, label)

def attr(x, y, label):
    rx = 145 if len(label)>23 else 95
    parts.append(f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="28" class="attribute"/>')
    text(x, y, label, 'attr-label')

# Relationships are drawn before nodes so borders and labels remain legible.
line('300,350 350,350'); line('530,350 580,350')
line('820,350 870,350'); line('1050,350 1100,350')
line('1340,350 1390,350'); line('1570,350 1620,350')
line('1680,384 1680,472'); line('1680,558 1680,630 1560,630 1560,700')
line('1760,384 1760,410 1900,410 1900,472'); line('1900,558 1900,730 1800,730')
# Attribute stems
for p in ['180,316 120,206','180,316 320,206', '700,316 600,206','700,316 830,206', '1220,316 1140,206','1220,316 1360,206', '1740,316 1660,206','1740,316 1870,206', '1680,768 1500,858','1730,768 1845,858']:
    line(p)
entity(180,350,'Продукт'); entity(700,350,'Компонент услуги'); entity(1220,350,'Подключение'); entity(1740,350,'Клиент'); entity(1680,734,'Связь представителей')
diamond(440,350,'содержит'); diamond(960,350,'используется'); diamond(1480,350,'оформлено')
diamond(1680,515,'ребёнок'); diamond(1900,515,'представитель')
for x,y,label in [(120,180,'ID продукта (PK)'),(320,180,'название'),(600,180,'ID компонента (PK)'),(830,180,'название, тип'),(1140,180,'ID подключения (PK)'),(1360,180,'дата начала, статус'),(1660,180,'ID клиента (PK)'),(1870,180,'ФИО, тип'),(1500,885,'ID связи (PK)'),(1845,885,'тип, законный представитель')]:
    attr(x,y,label)
for x,y,label in [(325,305,'1'),(555,305,'0..N'),(845,305,'1'),(1075,305,'0..N'),(1365,305,'0..N'),(1595,305,'1'),(1652,428,'1'),(1648,613,'0..N'),(1788,405,'1'),(1865,670,'0..N')]:
    text(x,y,label,'card')
text(1000,58,'Информационная модель базы данных «Детский»','entity-label')
text(1000,995,'PK — первичный ключ; 0..N — ноль или много; роли ребёнка и представителя относятся к одной сущности «Клиент».','note')
parts.append('</svg>')
svg='\n'.join(parts)
(OUT/'information-er.svg').write_text(svg,encoding='utf-8')
try:
    import resvg_py
except ImportError:
    print('SVG создан; для PNG установите resvg-py.')
else:
    (OUT/'information-er.png').write_bytes(resvg_py.svg_to_bytes(svg_path=str(OUT/'information-er.svg'),width=3000))
    print('SVG и PNG созданы.')
