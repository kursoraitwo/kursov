#!/usr/bin/env python3
"""Generate editable, source-based SVG diagrams for the coursework note (standard library only)."""
from html import escape
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'docs' / 'coursework-diagrams'
OUT.mkdir(parents=True, exist_ok=True)

class SVG:
    def __init__(self, width=960, height=540, title='Диаграмма'):
        self.w, self.h = width, height
        self.parts = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}" role="img" aria-labelledby="title">', f'<title id="title">{escape(title)}</title>', '<defs><marker id="arrow" markerWidth="10" markerHeight="8" refX="9" refY="4" orient="auto" markerUnits="userSpaceOnUse"><path d="M0,0 L10,4 L0,8 z" fill="#425871"/></marker></defs>', f'<rect width="{width}" height="{height}" fill="white"/>']
    def text(self,x,y,text,size=17,anchor='middle',color='#17283a',weight='normal'):
        self.parts.append(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-family="DejaVu Sans,Arial,sans-serif" font-size="{size}" font-weight="{weight}" fill="{color}">{escape(text)}</text>')
    def lines(self,x,y,lines,size=17,step=23,anchor='middle',color='#17283a',weight='normal'):
        for i,line in enumerate(lines): self.text(x,y+i*step,line,size,anchor,color,weight)
    def rect(self,x,y,w,h,fill='#eef4f8',stroke='#58748a',radius=8):
        self.parts.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{radius}" fill="{fill}" stroke="{stroke}" stroke-width="1.7"/>')
    def box(self,x,y,w,h,title,sub=(),fill='#eef4f8',size=18):
        self.rect(x,y,w,h,fill); self.text(x+w/2,y+29,title,size,weight='bold')
        if sub: self.lines(x+w/2,y+55,sub,14,20)
    def line(self,x1,y1,x2,y2,dashed=False,arrow=True,color='#425871'):
        self.parts.append(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{color}" stroke-width="1.7"'+(' stroke-dasharray="7 5"' if dashed else '')+(' marker-end="url(#arrow)"' if arrow else '')+'/>')
    def path(self,d,arrow=True,dashed=False):
        self.parts.append(f'<path d="{d}" fill="none" stroke="#425871" stroke-width="1.7"'+(' stroke-dasharray="7 5"' if dashed else '')+(' marker-end="url(#arrow)"' if arrow else '')+'/>')
    def ellipse(self,x,y,w,h,title,sub=(),fill='#eef4f8'):
        self.parts.append(f'<ellipse cx="{x+w/2}" cy="{y+h/2}" rx="{w/2}" ry="{h/2}" fill="{fill}" stroke="#58748a" stroke-width="1.7"/>'); self.text(x+w/2,y+h/2-5,title,16,weight='bold')
        if sub: self.lines(x+w/2,y+h/2+15,sub,13,16)
    def diamond(self,x,y,w,h,title):
        self.parts.append(f'<polygon points="{x+w/2},{y} {x+w},{y+h/2} {x+w/2},{y+h} {x},{y+h/2}" fill="#fff4dc" stroke="#a97722" stroke-width="1.8"/>'); self.text(x+w/2,y+h/2+6,title,15,weight='bold')
    def actor(self,x,y,title):
        self.parts.append(f'<circle cx="{x}" cy="{y}" r="10" fill="#eaf3f7" stroke="#425871" stroke-width="2"/><path d="M{x},{y+10} V{y+39} M{x-19},{y+20} H{x+19} M{x},{y+39} L{x-16},{y+60} M{x},{y+39} L{x+16},{y+60}" fill="none" stroke="#425871" stroke-width="2"/>'); self.text(x,y+82,title,16,weight='bold')
    def db(self,x,y,w,h,title,sub=()):
        self.parts.append(f'<path d="M{x},{y+12} C{x},{y-4} {x+w},{y-4} {x+w},{y+12} V{y+h-12} C{x+w},{y+h+4} {x},{y+h+4} {x},{y+h-12} Z" fill="#edf4f6" stroke="#58748a" stroke-width="1.8"/><path d="M{x},{y+12} C{x},{y+28} {x+w},{y+28} {x+w},{y+12}" fill="none" stroke="#58748a" stroke-width="1.5"/>'); self.text(x+w/2,y+43,title,18,weight='bold'); self.lines(x+w/2,y+67,sub,14,21)
    def table(self,x,y,w,title,rows,size=13):
        header=31; rh=20; h=header+len(rows)*rh+8
        self.rect(x,y,w,h,'#ffffff','#58748a',4); self.rect(x,y,w,header,'#24475f','#24475f',4); self.text(x+w/2,y+21,title,14,weight='bold',color='white')
        for i,row in enumerate(rows): self.text(x+9,y+header+16+i*rh,row,size,'start')
        return h
    def save(self,name):
        (OUT/f'{name}.svg').write_text('\n'.join(self.parts+['</svg>']),encoding='utf-8')

# 1.1–1.4: conceptual schematics for reviewed products (not screenshots)
def overview_box(s, x, title, subtitle, fill):
    s.rect(x,60,250,110,fill); s.text(x+125,91,title,20,weight='bold'); s.text(x+125,132,subtitle,18)

s=SVG(900,235,'Функциональная схема 1С:CRM для Банков'); s.text(450,30,'1С:CRM для Банков — историческое описание',22,weight='bold'); overview_box(s,35,'Клиенты и история','Контакты / обращения', '#eef4f8'); overview_box(s,325,'Процессы и каталог','Банковский каталог / задачи', '#e5f0f3'); overview_box(s,615,'KPI и доступ','Виджеты / роли', '#fff4dc'); s.line(285,112,325,112); s.line(575,112,615,112); s.text(450,208,'Снято с продажи; схема по опубликованному описанию, не скриншот.',17); s.save('01-01-1c-bank')

s=SVG(900,235,'Функциональная схема 1С:CRM для Беларуси'); s.text(450,30,'1С:CRM для Беларуси — CRM 3.1',22,weight='bold'); overview_box(s,35,'Клиенты и воронки','История / коммуникации', '#eef4f8'); overview_box(s,325,'Задачи и канбан','Процессы / интеграции', '#e5f0f3'); overview_box(s,615,'KPI и виджеты','Показатели / отчёты', '#fff4dc'); s.line(285,112,325,112); s.line(575,112,615,112); s.text(450,208,'Схема по опубликованному описанию; не скриншот интерфейса.',17); s.save('01-02-1c-belarus')

s=SVG(900,235,'Функциональная схема Битрикс24 CRM'); s.text(450,30,'Битрикс24 CRM — универсальная платформа',22,weight='bold'); overview_box(s,35,'Клиенты и история','Контакты / роли', '#eef4f8'); overview_box(s,325,'Автоматизация','Воронки / процессы', '#e5f0f3'); overview_box(s,615,'Отчёты','Аналитика / настройки', '#fff4dc'); s.line(285,112,325,112); s.line(575,112,615,112); s.text(450,208,'Схема по опубликованному описанию; не скриншот интерфейса.',17); s.save('01-03-bitrix')

s=SVG(900,235,'Функциональная схема Dynamics 365 Customer Service'); s.text(450,30,'Microsoft Dynamics 365 Customer Service',22,weight='bold'); overview_box(s,35,'Обращения и история','Взаимодействия', '#eef4f8'); overview_box(s,325,'Очереди и SLA','Маршрутизация / процессы', '#e5f0f3'); overview_box(s,615,'Отчёты и интеграции','Панели / аналитика', '#fff4dc'); s.line(285,112,325,112); s.line(575,112,615,112); s.text(450,208,'Схема по документации Microsoft; не скриншот интерфейса.',17); s.save('01-04-dynamics')

# 2.1: domain and context
s=SVG(940,470,'Контекстная модель'); s.box(335,155,275,145,'Система «Детский»',['Учёт клиентов и услуг','Управление продуктом','Роли и аудит'],'#e5f0f3')
s.actor(125,90,'Администратор'); s.actor(125,285,'Руководитель'); s.actor(805,90,'Менеджер продукта'); s.actor(805,285,'Аналитик')
for x,y in [(145,130),(145,325),(785,130),(785,325)]: s.line(x,y,335 if x<400 else 610,220 if y<200 else 235,False,False)
s.box(330,355,285,72,'Дети и родители',['Клиенты; не пользователи системы'],'#fff4dc',17); s.line(472,355,472,300,True); s.text(473,32,'Учетные записи сотрудников и данные клиентов разделены',18,weight='bold'); s.save('02-01-context')

# 2.2 service activity
s=SVG(890,590,'Деятельность подключения услуги'); s.box(305,18,280,58,'Выбор клиента и компонента',[], '#e5f0f3'); s.line(445,76,445,108); s.box(305,110,280,58,'Заполнение параметров услуги',[]); s.line(445,168,445,202); s.diamond(315,205,260,76,'Клиент и компонент активны?'); s.line(445,281,445,316); s.text(465,303,'Да',14); s.diamond(315,320,260,76,'Проверка данных и связей'); s.line(445,396,445,433); s.text(465,418,'Да',14); s.box(295,435,300,58,'Транзакция: подключение, детали, аудит',[], '#e5f0f3',17); s.line(445,493,445,535); s.box(305,535,280,48,'Результат сотруднику',[], '#e5f0f3',17); s.path('M575 243 H740 V285',True); s.path('M575 358 H740 V285',True); s.box(675,185,190,95,'Отказ / сообщение',['409 или 400'], '#fff4dc',16); s.text(620,227,'Нет',14); s.text(620,343,'Нет',14); s.save('02-02-service-activity')

# 2.3 gifts activity
s=SVG(900,690,'Деятельность назначения и выдачи подарка'); s.box(285,20,330,65,'Выбор активного ребёнка и подарка',[], '#e5f0f3'); s.line(450,85,450,120); s.diamond(300,120,300,82,'Возраст соответствует каталогу?'); s.line(450,202,450,240); s.text(470,225,'Да',14); s.box(280,242,340,64,'Назначение: подключение + GiftIssuances',[], '#e5f0f3',16); s.line(450,306,450,340); s.diamond(300,340,300,80,'Выдать сейчас?'); s.line(450,420,450,460); s.text(470,445,'Да',14); s.diamond(300,460,300,80,'Дата выдачи корректна?'); s.line(450,540,450,585); s.text(470,566,'Да',14); s.box(275,585,350,62,'Статус Issued, сотрудник и синхронизация',[], '#e5f0f3',16); s.path('M600 161 H775 V270',True); s.box(680,270,195,83,'Отказ / сообщение',['409; без фиксации'], '#fff4dc',15); s.path('M600 500 H775 V353',True); s.path('M300 380 H140 V440',True); s.box(35,440,210,75,'Назначен',['Ожидает выдачи'], '#eef4f8',16); s.text(632,150,'Нет',14); s.text(632,485,'Нет / дата в будущем',13); s.text(220,365,'Нет',14); s.save('02-03-gift-activity')

# 2.4 manager use case
s=SVG(940,500,'Варианты использования менеджера'); s.actor(95,195,'Менеджер продукта'); s.rect(230,25,670,450,'#ffffff','#8ba2b1',10); s.text(565,57,'Подсистема «Детский»',19,weight='bold'); cases=[(285,95,'Клиенты и связи'),(620,95,'Подключения услуг'),(285,210,'Компоненты / настройки'),(620,210,'Подарки / каталог'),(285,325,'Инициативы, задачи, риски'),(620,325,'Документы и отчёты')]
for x,y,t in cases: s.ellipse(x,y,235,75,t); s.line(145,235,x,y+37,False,False)
s.save('02-04-manager-usecases')

# 2.5 architecture
s=SVG(940,500,'Архитектура и размещение'); s.box(38,105,250,160,'Windows Forms',['MainForm / LoginForm','ClientsForm / ClientProductsForm','ApiClient (HTTP/JSON)']); s.box(355,105,235,160,'ASP.NET Core API',['Контроллеры','BearerHandler / роли','SqlRepository / аудит'],'#e5f0f3'); s.db(680,105,225,160,'SQL Server',['ChildProductDB','21 таблица / dbo']); s.line(288,180,355,180); s.text(322,165,'HTTP',13); s.line(590,180,680,180); s.text(635,165,'T-SQL',13); s.box(355,340,235,95,'ChildProduct.Shared',['DTO / валидация / KPI'],'#fff4dc'); s.path('M163 265 V385 H355',False,True); s.path('M472 265 V340',False,True); s.text(100,405,'Рабочее место сотрудника',15); s.text(472,467,'Общая библиотека подключена к обоим проектам',15); s.save('02-05-architecture')

# 2.6 sequence
s=SVG(980,620,'Последовательность подключения'); xs=[90,310,540,760,920]; labels=['Windows Forms','ApiClient','Контроллер','SqlRepository','SQL Server'];
for x,t in zip(xs,labels): s.box(x-73,18,146,62,t,[], '#e5f0f3',15); s.line(x,80,x,590,True,False)
for y,a,b,text in [(130,0,1,'POST /api/clientproducts'),(190,1,2,'HTTP + Bearer'),(250,2,3,'CreateClientProduct'),(310,3,4,'BEGIN / проверки'),(370,4,3,'Данные / результат'),(430,3,4,'INSERT + аудит / COMMIT'),(490,4,3,'Подтверждение'),(530,2,1,'201 / 400 / 409 / 503'),(575,1,0,'Результат / ошибка')]:
 s.line(xs[a]+7 if a<b else xs[a]-7,y,xs[b]-8 if a<b else xs[b]+8,y); s.text((xs[a]+xs[b])/2,y-8,text,13)
s.save('02-06-sequence')

# 2.7 module ER
s=SVG(1050,630,'ER-модель модуля клиентов');
entities={'cl':(30,235,215,'Clients',['PK ClientId','LastName / FirstName','BirthDate; ClientType; Status']), 'rel':(310,55,235,'ClientRelationships',['PK RelationshipId','FK ChildClientId → Clients','FK ParentClientId → Clients','IsLegalRepresentative']), 'cp':(365,265,250,'ClientProducts',['PK ClientProductId','FK ClientId → Clients','FK ComponentId → Components','Status / ServiceStatus']), 'dep':(750,50,255,'DepositDetails',['PK DepositDetailId','UQ/FK ClientProductId','RepresentativeClientId']), 'card':(750,210,255,'CardDetails',['PK CardDetailId','UQ/FK ClientProductId','Holder / Child / Parent']), 'ins':(750,370,255,'InsuranceDetails',['PK InsuranceDetailId','UQ/FK ClientProductId','RepresentativeClientId']), 'gift':(350,475,270,'GiftIssuances',['PK GiftIssuanceId','UQ/FK ClientProductId','FK ClientId / GiftId'])}
for key,(x,y,w,t,rows) in entities.items(): s.table(x,y,w,t,rows,16)
s.path('M245 280 H275 V105 H310',False); s.text(270,180,'1:N',12); s.path('M245 310 H365',False); s.text(305,295,'1:N',12); s.path('M615 310 H680 V100 H750',False); s.path('M615 330 H750',False); s.path('M615 350 H680 V420 H750',False); s.path('M490 385 V475',False); s.text(518,430,'1:0..1',12); s.table(35,470,235,'GiftCatalog',['PK GiftId','Name / AgeCategory','MinAge / MaxAge','IsActive'],15); s.path('M270 525 H350',False); s.text(310,510,'1:N',12); s.table(740,530,265,'ComponentServiceSettings',['PK/FK ComponentId','ServiceCategory / ServiceCode','Conditions / SettingsJson'],15); s.save('02-07-er-module')

# 2.8 classes
s=SVG(960,520,'Структура классов'); s.box(50,35,240,115,'ApiClient',['Get / Post / Put / Patch','SetSession / ClearSession','HTTP JSON / Bearer']); s.box(355,35,250,115,'Контроллеры',['Clients / ClientProducts','Gifts / Reports','[Authorize]']); s.box(675,35,245,115,'SqlRepository',['Open / Query / One / Write','Client* / Report*','Транзакции / аудит']); s.box(355,230,250,115,'Общие DTO',['ClientDto / ClientProductDto','Deposit / Card / Insurance','ClientReportDto'],'#fff4dc'); s.box(675,230,245,115,'Службы',['TokenService / PasswordHasher','BearerHandler','DomainException'],'#e5f0f3'); s.box(50,230,240,115,'Windows Forms',['MainForm / CrudForm','ClientsForm / GiftsForm','ClientReportsForm']); s.line(290,92,355,92,False,False); s.line(605,92,675,92,False,False); s.line(170,150,170,230,False,False); s.line(480,150,480,230,False,False); s.line(797,150,797,230,False,False); s.line(605,287,675,287,False,False); s.box(300,405,360,70,'Общие правила',['Roles / ClientCodes / ClientValidation / KpiCalculations'],'#eef4f8',17); s.path('M170 345 V438 H300',False,True); s.path('M480 345 V405',False,True); s.path('M797 345 V438 H660',False,True); s.save('02-08-classes')

# 2.9 client algorithm
s=SVG(830,535,'Алгоритм клиента и связей'); s.box(260,20,310,60,'Ввод клиента / выбор типа',[], '#e5f0f3'); s.line(415,80,415,115); s.diamond(260,115,310,80,'Обязательные поля корректны?'); s.line(415,195,415,233); s.text(435,216,'Да',13); s.box(260,235,310,60,'Проверка типа и существования',[]); s.line(415,295,415,330); s.diamond(260,330,310,80,'Связь: ребёнок / родитель / уникальность?'); s.line(415,410,415,450); s.text(435,432,'Да',13); s.box(260,450,310,60,'Запись клиента / связи и аудит',[], '#e5f0f3'); s.path('M570 155 H710 V270',True); s.path('M570 370 H710 V315',True); s.box(655,270,155,60,'400 / 409',[], '#fff4dc',17); s.text(630,142,'Нет',13); s.text(630,357,'Нет',13); s.save('02-09-client-algorithm')

# 2.10 auth
s=SVG(860,610,'Алгоритм авторизации'); s.box(270,20,320,58,'Логин и пароль → /api/auth/login',[], '#e5f0f3'); s.line(430,78,430,110); s.diamond(270,110,320,75,'Пользователь существует / активен?'); s.line(430,185,430,220); s.text(450,205,'Да',13); s.diamond(270,220,320,75,'PBKDF2 / соль / хеш совпадают?'); s.line(430,295,430,332); s.text(450,316,'Да',13); s.box(270,334,320,60,'Создать подписанный токен (HMAC)',[], '#e5f0f3'); s.line(430,394,430,430); s.box(270,430,320,60,'Вход / запись в AuditLogs',[], '#e5f0f3'); s.path('M590 148 H745 V280',True); s.path('M590 258 H745 V280',True); s.box(665,280,175,76,'401 / журнал',['Пароль не записывается'],'#fff4dc',16); s.text(635,135,'Нет',13); s.text(635,244,'Нет',13); s.box(260,535,340,58,'Повторный запрос: роль из БД и [Authorize]',[], '#eef4f8',15); s.line(430,490,430,535); s.save('02-10-auth-algorithm')

# 2.11 service algorithm
s=SVG(900,640,'Алгоритм подключения услуги'); s.box(290,18,320,55,'Выбор компонента «Детский»',[], '#e5f0f3'); s.line(450,73,450,107); s.box(290,108,320,55,'Категория: вклад / карта / страхование',[]); s.line(450,163,450,195); s.diamond(290,195,320,76,'Поля и связи корректны?'); s.line(450,271,450,306); s.text(470,290,'Да',13); s.box(280,307,340,62,'Валюта, суммы, роли участников / возраст',[], '#eef4f8',15); s.line(450,369,450,402); s.diamond(290,402,320,75,'Ограничения компонента соблюдены?'); s.line(450,477,450,515); s.text(470,497,'Да',13); s.box(280,515,340,65,'Транзакция: ClientProducts + деталь + аудит',[], '#e5f0f3',15); s.path('M610 233 H755 V360',True); s.path('M610 440 H755 V360',True); s.box(680,280,195,80,'400 / 409',['Без фиксации'], '#fff4dc',16); s.text(655,220,'Нет',13); s.text(655,425,'Нет',13); s.save('02-11-service-algorithm')

# 2.12 KPI algorithm
s=SVG(900,570,'Алгоритм KPI и отчётов'); s.box(280,20,340,62,'Период: первый день месяца',[], '#e5f0f3'); s.line(450,82,450,120); s.diamond(280,120,340,78,'План и факт заполнены?'); s.line(450,198,450,237); s.text(470,220,'Да',13); s.box(280,238,340,62,'Направление: больше / меньше — лучше',[]); s.line(450,300,450,340); s.diamond(280,340,340,78,'Делитель равен нулю?'); s.line(450,418,450,465); s.text(470,442,'Нет',13); s.box(280,465,340,62,'Округление до 2 знаков / CSV',[], '#e5f0f3'); s.path('M620 159 H760 V270',True); s.path('M620 379 H760 V270',True); s.box(690,270,190,82,'Пусто / особый случай',['0/0 → 100%'], '#fff4dc',15); s.text(650,147,'Нет',13); s.text(650,365,'Да',13); s.save('02-12-kpi-algorithm')

# 2.13 main UI schematic
s=SVG(960,520,'Схема главного окна'); s.rect(30,25,900,460,'#ffffff','#58748a',5); s.rect(30,25,900,70,'#24475f','#24475f',5); s.text(65,68,'Детский',25,'start','white','bold'); s.text(865,66,'Сотрудник · роль',17,'end','white'); s.rect(30,95,210,390,'#edf4f6','#58748a',0); s.lines(140,130,['Продукт','Компоненты','Клиенты','Инициативы','Задачи','Риски','KPI','Отчёты*','Пользователи*','Сменить пароль / Выйти'],15,29); s.box(280,125,610,80,'Область текущего раздела',['Форма открывается в центральной панели'], '#eef4f8',19); s.box(280,235,610,155,'Таблица / форма / отчёт',['DataGridView, фильтры и кнопки действий','Права определяются ролью'], '#ffffff',18); s.rect(30,450,900,35,'#edf4f6','#58748a',0); s.text(55,474,'Строка состояния: название открытой формы',15,'start'); s.text(760,420,'* доступ зависит от роли',13); s.save('02-13-ui-main')

# 2.14 UI clients schematic
s=SVG(960,505,'Схема клиентской карточки'); s.rect(30,25,900,455,'#ffffff','#58748a',5); s.rect(30,25,900,58,'#24475f','#24475f',5); s.text(55,61,'Карточка клиента — схема интерфейса, не скриншот',21,'start','white','bold'); tabs=[(55,'Карточка'),(235,'Представители'),(465,'Комплексный продукт'),(755,'Подарки*')]
for x,t in tabs: s.box(x,108,160 if x<700 else 145,58,t,[], '#eef4f8',14)
s.box(55,190,400,235,'Основные данные',['Фамилия / имя','Дата рождения / тип','Телефон / статус','Создан / изменён'], '#ffffff',17); s.box(475,190,425,235,'Связи и услуги',['Связанный ребёнок / родитель','Флаг законного представителя','История и статусы','Кнопки действий по роли'], '#eef4f8',17); s.text(65,460,'* Вкладка подарков показана для клиента типа «Ребёнок»',14,'start'); s.save('02-14-ui-client')

# A1 role use cases
s=SVG(1030,560,'Варианты использования остальных ролей'); s.rect(230,30,770,500,'#ffffff','#8ba2b1',8); s.text(615,60,'Ролевая модель: права проверяются на сервере',20,weight='bold')
for x,y,t in [(80,80,'Admin'),(80,255,'Head'),(80,410,'Analyst')]: s.actor(x,y,t)
for x,y,t in [(280,100,'Пользователи / роли'),(690,100,'Справочники / аудит'),(280,245,'Решения по инициативам'),(690,245,'Статусы задач / отчёты'),(280,390,'KPI / значения'),(690,390,'Просмотр услуг и отчётов')]: s.ellipse(x,y,240,65,t)
for y in [120,295,450]: s.line(125,y,280,132 if y==120 else 277 if y==295 else 422,False,False)
s.line(125,120,690,132,False,False); s.line(125,295,690,277,False,False); s.line(125,450,690,422,False,False); s.save('a-01-role-usecases')

# B1 full physical ER diagram (landscape), central entity plus relations
s=SVG(1400,980,'Полная физическая модель базы данных')
cols=[(35,50),(365,50),(695,50),(1025,50)]
entries=[
(35,55,290,'Roles',['PK Id','Code / Name']), (35,195,290,'Users',['PK Id; FK RoleId → Roles','Login / PasswordHash / Salt','SecurityStamp / IsActive']), (35,365,290,'DictionaryItems',['PK Id','Category / Code; UQ(Category,Code)']), (35,530,290,'AuditLogs',['PK Id; FK UserId → Users','Action / Entity / EntityId']), (35,695,290,'Documents',['PK Id; FK ProductId / InitiativeId','Title / FileName / Content']),
(365,55,290,'Products',['PK Id; FK OwnerId → Users','Name UQ / Status']), (365,210,290,'Components',['PK Id; FK ProductId → Products','Name / Type / Status']), (365,365,290,'Initiatives',['PK Id; FK ProductId / ComponentId','FK ProposedBy / ApprovedBy → Users']), (365,530,290,'Tasks',['PK Id; FK ProductId / InitiativeId','FK ComponentId / AssigneeId / CreatedBy']), (365,695,290,'Risks',['PK Id; FK ProductId / InitiativeId','FK OwnerId / CreatedBy → Users']),
(695,55,290,'KPI',['PK Id; FK ProductId / ComponentId','Name / Unit / Direction']), (695,210,290,'KPIValues',['PK Id; FK KpiId → KPI','UQ(KpiId,PeriodStart); FK UpdatedBy']), (695,365,290,'Clients',['PK ClientId','BirthDate / ClientType / Status']), (695,530,290,'ClientRelationships',['PK RelationshipId','FK ChildClientId / ParentClientId → Clients','UQ(ChildClientId,ParentClientId)']), (695,695,290,'ClientProducts',['PK ClientProductId','FK ClientId / ComponentId / CreatedBy','Status / ServiceStatus']),
(1025,55,335,'DepositDetails',['PK DepositDetailId; UQ/FK ClientProductId','FK RepresentativeClientId / OpenedByUserId']), (1025,210,335,'CardDetails',['PK CardDetailId; UQ/FK ClientProductId','FK Holder / Child / Parent → Clients']), (1025,365,335,'InsuranceDetails',['PK InsuranceDetailId; UQ/FK ClientProductId','FK RepresentativeClientId → Clients']), (1025,530,335,'ComponentServiceSettings',['PK/FK ComponentId → Components','ServiceCategory / ServiceCode','SettingsJson (ISJSON)']), (1025,695,335,'GiftCatalog',['PK GiftId; Name UQ','AgeCategory / MinAge / MaxAge']), (1025,805,335,'GiftIssuances',['PK GiftIssuanceId; UQ/FK ClientProductId','FK ClientId / GiftId / IssuedByUserId'])]
for x,y,w,t,rows in entries: s.table(x,y,w,t,rows,16)
# Lines are deliberately routed in gutters; each represents existing FK(s), see legend.
for d in ['M325 245 H355 V105 H365','M180 135 V195','M325 245 H340 V580 H325','M325 245 H350 V745 H325','M510 134 V210','M510 289 V365','M510 464 V530','M510 629 V695','M655 260 H675 V100 H695','M840 150 V210','M840 464 V530','M985 740 H1005 V105 H1025','M985 740 H1005 V255 H1025','M985 740 H1005 V410 H1025','M655 255 H675 V25 H1190 V530','M985 740 H1005 V845 H1025','M1190 790 V805']:
 s.path(d,False)
s.text(700,950,'Линии — существующие FK; PK — первичный ключ; UQ — уникальность; детали: приложение В и SQL-скрипты.',13); s.save('b-01-er-full')

# 3.1 login UI schematic
s=SVG(960,510,'Схема окна входа'); s.rect(30,25,900,455,'#ffffff','#58748a',5); s.rect(30,25,900,65,'#24475f','#24475f',5); s.text(55,65,'Детский — вход в систему',23,'start','white','bold'); s.box(240,125,480,295,'Адрес API и учётная запись',['http://localhost:5080/','Логин / пароль','Войти / Регистрация','Ошибки: 400 / 401 / 503'], '#eef4f8',19); s.text(480,455,'Авторская схема по LoginForm.cs; не скриншот',15); s.save('03-01-ui-login')

# 3.2 gift UI schematic
s=SVG(960,520,'Схема окна подарков'); s.rect(30,25,900,465,'#ffffff','#58748a',5); s.rect(30,25,900,65,'#24475f','#24475f',5); s.text(55,65,'Подарки — схема интерфейса, не скриншот',21,'start','white','bold'); s.box(55,115,820,70,'Каталог / назначения / выдачи',['Поиск, фильтры по статусу и ребёнку'], '#eef4f8',18); s.box(55,210,385,210,'Каталог',['Название / возрастная категория','Диапазон возраста','Доступность'], '#ffffff',17); s.box(465,210,410,210,'Назначение / выдача',['Ребёнок / подарок / статус','Дата выдачи / сотрудник','Кнопки доступны менеджеру'], '#eef4f8',17); s.text(65,462,'Подарки оформляются отдельно от обычного подключения',15,'start'); s.save('03-02-ui-gifts')

# 3.3 reports UI schematic
s=SVG(960,520,'Схема отчёта по клиентам'); s.rect(30,25,900,465,'#ffffff','#58748a',5); s.rect(30,25,900,65,'#24475f','#24475f',5); s.text(55,65,'Отчёты по клиентам — схема, не скриншот',21,'start','white','bold'); s.box(55,110,820,72,'Обновить отчёт / Экспорт CSV',['Сводка: дети, родители, услуги и статусы'], '#eef4f8',18); s.box(55,210,820,210,'Семь вкладок',['Дети с услугами / Вклады / Карточки по типу','Карточки: детали / Активное страхование','Получившие подарки / Использование компонентов'], '#ffffff',18); s.text(65,462,'Head, ProductManager и Analyst; администратор не имеет доступа',15,'start'); s.save('03-03-ui-reports')

# B.2 detailed client physical ER (legend in table / note)
s=SVG(1100,820,'Физическая модель клиентского модуля');
for x,y,w,t,rows in [(35,40,310,'Clients',['PK ClientId int IDENTITY','LastName / FirstName nvarchar(100)','BirthDate date; ClientType nvarchar(24)','Phone nvarchar(30) NULL','Status nvarchar(24)']), (395,40,310,'ClientRelationships',['PK RelationshipId int IDENTITY','FK ChildClientId / ParentClientId int','UQ(ChildClientId,ParentClientId)','RelationshipType nvarchar(40)','IsLegalRepresentative bit']), (750,40,315,'ComponentServiceSettings',['PK/FK ComponentId int','ServiceCategory nvarchar(32)','ServiceCode nvarchar(64) NULL','Conditions nvarchar(2000)','SettingsJson nvarchar(max); ISJSON']), (35,295,310,'ClientProducts',['PK ClientProductId int IDENTITY','FK ClientId int / ComponentId int','StartDate / EndDate date','Status / ServiceStatus nvarchar(24)','CreatedByUserId int NULL']), (395,295,310,'DepositDetails',['PK DepositDetailId int IDENTITY','UQ/FK ClientProductId int','Currency nvarchar(3); InitialAmount decimal(18,2)','InterestRate decimal(9,4); TermMonths int','RepresentativeClientId int NULL']), (750,295,315,'CardDetails',['PK CardDetailId int IDENTITY','UQ/FK ClientProductId int','CardholderClientId / RelatedChildClientId int','RelatedParentClientId int NULL','ExpirationDate date; TermMonths int NULL']), (35,550,310,'InsuranceDetails',['PK InsuranceDetailId int IDENTITY','UQ/FK ClientProductId int','RepresentativeClientId int','CoverageAmount / InsurancePremium decimal(18,2)','StartDate / EndDate date']), (395,550,310,'GiftCatalog',['PK GiftId int IDENTITY','Name nvarchar(200) UQ','AgeCategory nvarchar(100)','MinAge / MaxAge int','IsActive bit']), (750,550,315,'GiftIssuances',['PK GiftIssuanceId int IDENTITY','UQ/FK ClientProductId int','FK ClientId / GiftId int','GiftDate date NULL; IssuedByUserId int NULL','Status nvarchar(24)'])]: s.table(x,y,w,t,rows,15)
for d in ['M345 105 H395','M190 180 V295','M345 355 H395','M345 380 H365 V265 H730 V355 H750','M190 435 V550','M345 400 H365 V510 H730 V610 H750','M705 610 H750']:
 s.path(d,False)
s.text(550,780,'Линии — связи FK; UQ — уникальность; внешние FK: Components и Users (см. Б.1).',15); s.save('b-02-client-physical')
