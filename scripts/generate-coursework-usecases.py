#!/usr/bin/env python3
"""Generate standalone UML use-case diagrams for coursework section 2.3.

Run: python scripts/generate-coursework-usecases.py [--png]
SVGs are editable; PNGs are optional and require resvg-py.
"""
from __future__ import annotations

import argparse
import math
from html import escape
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'docs' / 'coursework-diagrams'
W, H = 1600, 1180
RED = '#b3262e'
INK = '#202932'
MUTED = '#586574'
ACTOR = (800, 555)


class Diagram:
    def __init__(self, title: str, description: str):
        self.title = title
        self.parts = [
            f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" role="img" aria-labelledby="title desc">',
            f'<title id="title">{escape(title)}</title>',
            f'<desc id="desc">{escape(description)}</desc>',
            '<defs><marker id="arrow" markerWidth="10" markerHeight="8" refX="9" refY="4" orient="auto" markerUnits="userSpaceOnUse"><path d="M0,0 L10,4 L0,8 Z" fill="#b3262e"/></marker></defs>',
            f'<rect width="{W}" height="{H}" fill="white"/>',
        ]
        self.nodes: dict[str, dict] = {}

    def text(self, x, y, value, size=24, anchor='middle', color=INK, weight='normal', halo=True, family='DejaVu Sans,Arial,sans-serif'):
        outline = ' stroke="white" stroke-width="7" paint-order="stroke" stroke-linejoin="round"' if halo else ''
        self.parts.append(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-family="{family}" font-size="{size}" font-weight="{weight}" fill="{color}"{outline}>{escape(value)}</text>')

    def node(self, key, x, y, code, lines, label, main=True, width=112, height=44):
        self.nodes[key] = dict(x=x, y=y, w=width, h=height, code=code, lines=lines, label=label, main=main)

    @staticmethod
    def boundary(node, toward):
        x, y = node['x'], node['y']
        dx, dy = toward[0]-x, toward[1]-y
        if dx == 0 and dy == 0:
            return x, y
        scale = 1 / math.sqrt((dx/(node['w']/2))**2 + (dy/(node['h']/2))**2)
        return x+dx*scale, y+dy*scale

    def line(self, x1, y1, x2, y2, dashed=False, arrow=True):
        dash = ' stroke-dasharray="9 7"' if dashed else ''
        marker = ' marker-end="url(#arrow)"' if arrow else ''
        self.parts.append(f'<line x1="{x1:.2f}" y1="{y1:.2f}" x2="{x2:.2f}" y2="{y2:.2f}" stroke="{RED}" stroke-width="2.6"{dash}{marker}/>')

    def association(self, key):
        n = self.nodes[key]
        dx, dy = n['x']-ACTOR[0], n['y']-ACTOR[1]
        length = math.hypot(dx, dy) or 1
        start = (ACTOR[0] + dx/length*72, ACTOR[1] + dy/length*72)
        if n['y'] > 740 and n['x'] < 800:
            points = [(765, 620), (560, 620)]
        elif key == 'initiatives' and n['y'] > 740:
            points = [(835, 620), (1020, 620), (1020, 920)]
        elif n['y'] > 740 and n['x'] <= 1250:
            points = [(835, 620), (1020, 620)]
        elif key == 'tasks' and n['y'] > 740:
            points = [(835, 620), (1020, 620), (1020, 920)]
        else:
            points = [start]
        end = self.boundary(n, points[-1])
        points.append(end)
        for a, b in zip(points, points[1:]):
            self.line(*a, *b, arrow=b == end)

    def relation(self, source, target, label, label_at=None):
        a, b = self.nodes[source], self.nodes[target]
        start = self.boundary(a, (b['x'], b['y']))
        end = self.boundary(b, (a['x'], a['y']))
        self.line(*start, *end, dashed=True)
        if label_at is None:
            label_at = ((start[0]+end[0])/2, (start[1]+end[1])/2-12)
        x, y = label_at
        width = max(108, len(label)*12)
        self.parts.append(f'<rect x="{x-width/2}" y="{y-21}" width="{width}" height="28" fill="white"/>')
        self.text(x, y, label, 19, color=RED, weight='bold', halo=False)

    def draw_nodes(self):
        for n in self.nodes.values():
            x, y, w, h = n['x'], n['y'], n['w'], n['h']
            self.parts.append(f'<ellipse cx="{x}" cy="{y}" rx="{w/2}" ry="{h/2}" fill="white" stroke="{RED}" stroke-width="2.6"/>')
        for n in self.nodes.values():
            x, y = n['label']
            self.text(x, y, n['code'], 19, color=RED, weight='bold')
            for i, line in enumerate(n['lines']):
                self.text(x, y+27+i*27, line, 23)

    def actor(self, name, code):
        x, y = ACTOR
        self.parts.append(f'<circle cx="{x}" cy="{y-43}" r="18" fill="white" stroke="{RED}" stroke-width="3.2"/>')
        self.parts.append(f'<path d="M{x} {y-25} V{y+24} M{x-35} {y-8} H{x+35} M{x} {y+24} L{x-29} {y+65} M{x} {y+24} L{x+29} {y+65}" fill="none" stroke="{RED}" stroke-width="3.2" stroke-linecap="round"/>')
        self.text(x, y+101, name, 29, color=INK, weight='bold')
        self.text(x, y+130, f'({code})', 22, color=MUTED)

    def caption(self):
        self.text(800, 1150, self.title, 29, weight='bold', halo=False, family='DejaVu Serif,serif')

    def save(self, filename):
        OUT.mkdir(parents=True, exist_ok=True)
        path = OUT/(filename+'.svg')
        path.write_text('\n'.join(self.parts+['</svg>']), encoding='utf-8')
        return path


def common(d: Diagram):
    d.node('login', 325, 240, 'ВИ-1', ['Вход в систему'], (245, 295))
    d.node('credentials', 145, 95, 'ВИ-2', ['Ввод логина и пароля'], (145, 28), False)
    d.node('auth', 510, 95, 'ВИ-3', ['Аутентификация'], (510, 28), False)
    d.node('password', 290, 385, 'ВИ-4 / ВИ-5', ['Смена пароля / выход'], (205, 445))


def clients(d: Diagram):
    d.node('clients', 155, 540, 'ВИ-6–8 / ВИ-12', ['Клиенты, поиск,', 'карточка и связи'], (155, 600))


def reports(d: Diagram):
    d.node('reports', 1120, 130, 'ВИ-47 / ВИ-48', ['Отчёты'], (1120, 50))
    d.node('export', 800, 130, 'ВИ-49', ['Экспорт CSV'], (800, 50), False)


def base(d: Diagram):
    d.node('base', 520, 990, 'ВИ-16 / ВИ-27', ['Продукт, компоненты', 'и документы: просмотр'], (520, 1050))


def render(d: Diagram, actor_name: str, actor_code: str, relations, filename: str):
    for key, n in d.nodes.items():
        if n['main']:
            d.association(key)
    for relation in relations:
        d.relation(*relation)
    d.draw_nodes()
    d.actor(actor_name, actor_code)
    d.caption()
    return d.save(filename)


def common_relations():
    return [('login', 'credentials', '«include»', (245, 155)), ('login', 'auth', '«include»', (425, 155))]


def report_relations():
    return [('export', 'reports', '«extend»', (960, 105))]


def product_manager():
    d = Diagram('Рисунок 2.6 — Варианты использования менеджера продукта', 'UML use-case diagram for ProductManager: clients, relationships, services, gifts, initiatives, tasks, risks and reports.')
    common(d); clients(d); reports(d)
    d.node('edit_client', 175, 705, 'ВИ-9–11', ['Добавление / изменение', 'и статус клиента'], (170, 765))
    d.node('relationships', 330, 855, 'ВИ-13–15', ['Связи ребёнок–родитель', 'и их проверка'], (300, 920))
    d.node('product', 520, 990, 'ВИ-16–20 / ВИ-27', ['Продукт, компоненты,', 'настройки и документы'], (500, 1050))
    d.node('service', 1330, 285, 'ВИ-22 / ВИ-24 / ВИ-25', ['Подключение услуги'], (1390, 220))
    d.node('validation', 1410, 450, 'ВИ-26', ['Проверка условий'], (1430, 515), False)
    d.node('service_edit', 1330, 610, 'ВИ-21 / ВИ-23', ['Просмотр и изменение', 'подключений / статусов'], (1390, 675))
    d.node('gifts', 1120, 755, 'ВИ-30 / ВИ-31', ['Назначение и выдача', 'подарков'], (1180, 820))
    d.node('gift_check', 925, 900, 'ВИ-32', ['Проверка возраста', 'и даты выдачи'], (910, 965), False)
    d.node('catalog', 1450, 790, 'ВИ-28 / ВИ-29 / ВИ-33', ['Каталог и история', 'подарков'], (1470, 850))
    d.node('initiatives', 1150, 990, 'ВИ-34–36', ['Инициативы: управление,', 'подача и отзыв'], (1150, 1050))
    d.node('tasks', 1460, 990, 'ВИ-38–42', ['Задачи и риски'], (1460, 1050))
    d.node('kpi', 750, 990, 'ВИ-43', ['Просмотр KPI'], (750, 1050))
    relations = common_relations()+report_relations()+[
        ('service', 'validation', '«include»', (1480, 365)),
        ('gifts', 'gift_check', '«include»', (935, 840)),
    ]
    return render(d, 'Менеджер продукта', 'ProductManager', relations, '02-06-usecases-productmanager')


def head():
    d = Diagram('Рисунок 2.7 — Варианты использования руководителя', 'UML use-case diagram for Head: initiative decisions, task status, services, gifts, KPI and reports.')
    common(d); clients(d); reports(d); base(d)
    d.node('services', 175, 705, 'ВИ-19 / ВИ-21', ['Подключения и настройки', 'услуг: просмотр'], (170, 765))
    d.node('gifts', 330, 855, 'ВИ-28 / ВИ-33', ['Каталог и выдачи', 'подарков: просмотр'], (300, 920))
    d.node('initiative', 1330, 285, 'ВИ-34 / ВИ-37', ['Просмотр инициатив', 'и принятие решения'], (1390, 220))
    d.node('tasks', 1390, 470, 'ВИ-38 / ВИ-40', ['Просмотр и изменение', 'статуса задачи'], (1430, 535))
    d.node('risks', 1390, 655, 'ВИ-41', ['Просмотр рисков'], (1430, 715))
    d.node('kpi', 1390, 840, 'ВИ-43', ['Просмотр KPI'], (1430, 900))
    return render(d, 'Руководитель', 'Head', common_relations()+report_relations(), '02-07-usecases-head')


def analyst():
    d = Diagram('Рисунок 2.8 — Варианты использования аналитика', 'UML use-case diagram for Analyst: KPI definitions, plan and actual values, calculations, services, gifts and reports.')
    common(d); clients(d); reports(d); base(d)
    d.node('services', 175, 705, 'ВИ-19 / ВИ-21', ['Подключения и настройки', 'услуг: просмотр'], (170, 765))
    d.node('gifts', 330, 855, 'ВИ-28 / ВИ-33', ['Каталог и выдачи', 'подарков: просмотр'], (300, 920))
    d.node('kpi', 1330, 285, 'ВИ-44', ['Управление KPI'], (1390, 220))
    d.node('values', 1390, 470, 'ВИ-45', ['Ввод плана и факта'], (1270, 535))
    d.node('calc', 1390, 655, 'ВИ-46', ['Расчёт достижения'], (1430, 715), False)
    d.node('kpi_read', 1390, 840, 'ВИ-43', ['Просмотр KPI'], (1430, 900))
    relations = common_relations()+report_relations()+[('values', 'calc', '«include»', (1470, 570))]
    return render(d, 'Аналитик', 'Analyst', relations, '02-08-usecases-analyst')


def admin():
    d = Diagram('Рисунок А.1 — Варианты использования администратора', 'UML use-case diagram for Admin: users, roles, dictionaries, audit and approved initiative deletion.')
    common(d); clients(d)
    d.node('users', 175, 705, 'ВИ-50', ['Просмотр пользователей'], (170, 765))
    d.node('edit_user', 330, 855, 'ВИ-51', ['Добавление / изменение', 'пользователя'], (300, 920))
    d.node('fields', 500, 980, 'ВИ-52', ['Данные пользователя'], (470, 1050), False)
    d.node('deactivate', 810, 990, 'ВИ-53', ['Деактивация пользователя'], (835, 1050))
    d.node('roles', 1330, 285, 'ВИ-54', ['Управление ролями'], (1390, 220))
    d.node('dictionaries', 1390, 470, 'ВИ-55', ['Справочники'], (1430, 535))
    d.node('audit', 1390, 655, 'ВИ-56', ['Журнал аудита'], (1430, 715))
    d.node('initiative_delete', 1390, 840, 'ВИ-57', ['Удаление утверждённой', 'инициативы'], (1430, 900))
    d.node('kpi', 800, 130, 'ВИ-43', ['Просмотр KPI'], (800, 50))
    d.node('base', 1120, 130, 'ВИ-16 / ВИ-27', ['Продукт, компоненты', 'и документы: просмотр'], (1120, 50))
    d.node('workflow', 1150, 990, 'ВИ-34 / ВИ-38 / ВИ-41', ['Инициативы, задачи', 'и риски: просмотр'], (1150, 1050))
    relations = common_relations()+[('edit_user', 'fields', '«include»', (430, 890))]
    return render(d, 'Администратор', 'Admin', relations, 'a-01-usecases-admin')


def png(svg: Path):
    try:
        import resvg_py
    except ImportError:
        return None
    path = svg.with_suffix('.png')
    path.write_bytes(resvg_py.svg_to_bytes(svg_path=str(svg), width=2400, font_dirs=['/usr/share/fonts/truetype/dejavu', '/usr/share/fonts/truetype/liberation2', '/usr/share/fonts/truetype/liberation']))
    return path


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--png', action='store_true', help='also render PNG fallbacks if resvg-py is installed')
    args = parser.parse_args()
    for path in (product_manager(), head(), analyst(), admin()):
        print(path)
        if args.png:
            rendered = png(path)
            print(rendered if rendered else 'PNG skipped: install resvg-py to render fallbacks.')


if __name__ == '__main__':
    main()
