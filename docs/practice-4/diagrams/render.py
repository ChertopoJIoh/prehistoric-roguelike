"""Generate SVG versions of the UML diagrams. Requires Python 3 and Graphviz dot.
Run from any directory: python render.py.
"""
from pathlib import Path
from html import escape
import subprocess

HERE = Path(__file__).parent
FONT = "DejaVu Sans"
COLORS = dict(ink="#25354a", muted="#52677b", line="#52677b", paper="#ffffff",
              classhead="#e1ecf5", classbody="#f9fbfd", accent="#1f6786")

def h(s):
    return escape(s, quote=True)

def class_diagram(name, classes, relations, ranks=()):
    nodes=[]
    for ident, label, attrs, methods in classes:
        rows=[f'<TR><TD BGCOLOR="{COLORS["classhead"]}" ALIGN="CENTER"><B>{h(label)}</B></TD></TR>']
        for values in (attrs,methods):
            if values:
                rows.append('<TR><TD ALIGN="LEFT" BALIGN="LEFT" BGCOLOR="#f9fbfd">' + '<BR ALIGN="LEFT"/>'.join(h(x) for x in values) + '</TD></TR>')
        nodes.append(f'{ident} [label=<<TABLE BORDER="1" CELLBORDER="0" CELLSPACING="0" CELLPADDING="8" COLOR="#65798c">{"".join(rows)}</TABLE>>];')
    edges=[]
    for a,b,kind,label in relations:
        attrs = {'assoc':'arrowhead=vee','dep':'arrowhead=vee,style=dashed','impl':'arrowhead=empty,style=dashed',
                 'comp':'dir=both,arrowtail=diamond,arrowhead=none'}[kind]
        edges.append(f'{a} -> {b} [{attrs}, label="{label}"];')
    groups=['{rank=same; '+'; '.join(r)+';}' for r in ranks]
    dot='digraph UML {\n graph [bgcolor="white", rankdir=TB, pad=0.25, nodesep=0.48, ranksep=0.85, splines=polyline];\n node [shape=plain,fontname="DejaVu Sans",fontsize=11];\n edge [fontname="DejaVu Sans",fontsize=9,color="#52677b",fontcolor="#31475b",arrowsize=0.8];\n'+'\n'.join(nodes+edges+groups)+'\n}'
    (HERE/(name+'.dot')).write_text(dot,encoding='utf-8')
    subprocess.run(['dot','-Tsvg',str(HERE/(name+'.dot')),'-o',str(HERE/(name+'.svg'))],check=True)

class_diagram('01-combat',[
    ('Controller','PlayerController',['+ Health: Health','+ IsRolling: bool'],['+ AttackRequested: event','+ AbilityRequested: event']),
    ('Weapon','PlayerWeapon',['+ Current: WeaponData','+ CurrentDamage: int'],['+ Equip(weapon: WeaponData)','~ DamageFor(weapon): int','− TryAttack()','− PerformBasicAttack()','− ApplyHits(…)']),
    ('Data','WeaponData',['+ baseDamage: float','+ primaryAttribute: AttributeType','+ primaryScaling: float','+ hasSecondaryAttribute: bool','+ secondaryAttribute: AttributeType','+ secondaryScaling: float','+ attackProjectileSpeed: float'],[]),
    ('Calc','DamageCalculator «static»',[],['+ Compute(baseDamage, k1, a1, k2, a2): int','+ Compute(weapon, attributes, multiplier): int']),
    ('Attr','«interface» IAttributeSource',[],['+ Get(type: AttributeType): int']),
    ('Health','Health',['− maxHealth: int','− invulnerableLocks: int','− invulnerableTimer: float','+ Current: int','+ IsDead: bool','+ IsInvulnerable: bool'],['+ TakeDamage(amount: int): bool','+ Heal(amount: int)','+ Kill()','+ Revive()','+ Died: event']),
    ('Enemy','EnemyAgent',[],[]),
    ('Sight','TerrainSight',[],['+ CanReach(…): bool']),
],[
    ('Weapon','Controller','assoc','подписка'),('Weapon','Data','assoc','экипирует'),('Weapon','Calc','dep','рассчитывает'),
    ('Weapon','Health','dep','урон'),('Weapon','Sight','assoc','достижимость'),('Calc','Data','dep','читает'),
    ('Calc','Attr','dep','читает'),('Controller','Health','assoc','ссылка'),('Enemy','Health','assoc','свой / цели')
], [('Weapon','Enemy'),('Data','Calc','Controller','Sight')])

class_diagram('02-progression',[
    ('Attr','«interface» IAttributeSource',[],['+ Get(type: AttributeType): int']),
    ('Player','PlayerAttributes',['+ Level: int','+ Xp: int','+ UnspentPoints: int','+ AttackSpeedMultiplier: float','+ AbilityCooldownMultiplier: float'],['+ AddXp(amount: int)','+ Get(type): int','+ TrySpendPoint(type): bool','~ TrySpendUpgradePoint(): bool','+ LeveledUp, Changed: events']),
    ('Progress','LevelProgression',['− strength: int','− agility: int','− intelligence: int','+ Level, Xp, UnspentPoints: int','+ XpToNextLevel: int'],['+ XpForLevel(level: int): int','+ AddXp(amount: int)','+ Get(type): int','+ TrySpendPoint(type): bool','+ TrySpendUpgradePoint(): bool','+ LeveledUp: event']),
    ('Evo','PlayerEvolution',['~ Current: EvolutionStage','~ StageIndex: int'],['~ Init(stats, renderer)','− OnLeveledUp(level: int)','− UpdateStage(level: int)']),
    ('Stage','EvolutionStage',['+ requiredLevel: int'],[]),
    ('XP','XpReward',['− amount: int'],['+ Init(target: Health, xp: int)','− Grant()']),
    ('Health','Health',['+ IsDead: bool'],['+ SetMax(value: int, fill: bool)','+ Heal(amount: int)','+ Died: event']),
    ('Game','GameBootstrap',['+ PlayerAttributes: PlayerAttributes'],[]),
],[
    ('Player','Attr','impl','реализует'),('Progress','Attr','impl','реализует'),('Player','Progress','comp','1'),
    ('Player','Health','assoc','параметры'),('Evo','Player','assoc','подписка'),('Evo','Stage','assoc','0..*'),
    ('XP','Health','assoc','Died'),('XP','Game','dep','Instance'),('Game','Player','assoc','ссылка'),('XP','Player','dep','AddXp')
], [('XP','Evo','Game'),('Player','Stage'),('Progress','Health')])

# Activity diagram: use the same event flow as the editable Mermaid version.
activity = '''digraph Activity {
graph [rankdir=TB,bgcolor="white",pad=0.25,nodesep=0.3,ranksep=0.46,splines=polyline,labelloc=t];
node [shape=box,style="rounded,filled",fillcolor="#f4f8fc",color="#52677b",fontname="DejaVu Sans",fontsize=10,margin="0.13,0.10"];
edge [fontname="DejaVu Sans",fontsize=9,color="#52677b",fontcolor="#31475b",arrowsize=0.72];
start [shape=circle,label="",width=0.19,height=0.19,fixedsize=true,style=filled,fillcolor="#25354a",color="#25354a"];
end [shape=doublecircle,label="",width=0.23,height=0.23,fixedsize=true,style=filled,fillcolor="#25354a",color="#25354a"];
click [label="Игрок нажимает ЛКМ"];
ready [shape=diamond,label="Атака разрешена?",style=filled,fillcolor="#fff3d8"];
motion [label="Начать анимацию атаки"];
strike [shape=diamond,label="Кадр удара достигнут\nбез прерывания?",style=filled,fillcolor="#fff3d8"];
target [shape=diamond,label="Цель допустима\nи достижима?",style=filled,fillcolor="#fff3d8"];
accept [shape=diamond,label="Цель жива, урон > 0,\nнет неуязвимости?",style=filled,fillcolor="#fff3d8"];
reject [label="Пропустить цель / false"];
hp [label="Уменьшить HP;\nDamaged, Changed"];
dead [shape=diamond,label="HP = 0?",style=filled,fillcolor="#fff3d8"];
inv [label="При необходимости\nвключить таймер защиты"];
die [label="IsDead = true; Died"];
context [shape=diamond,label="GameBootstrap и\nPlayerAttributes существуют?",style=filled,fillcolor="#fff3d8"];
xp [shape=diamond,label="Герой жив\nи награда > 0?",style=filled,fillcolor="#fff3d8"];
add [label="Добавить XP к остатку"];
threshold [shape=diamond,label="XP достиг порога?",style=filled,fillcolor="#fff3d8"];
level [label="Вычесть порог;\nуровень +1, очко +1"];
evo [label="LeveledUp; обновить\nстадию и эффект"];
changed [label="Сохранить остаток XP; Changed"];
popup [label="Показать +XP"];
other [label="Продолжить обработку Died"];
success [label="Вернуть true; эффекты попадания"];
start -> click -> ready;
ready -> motion [label="да"]; ready -> end [label="нет",minlen=4];
motion -> strike;
strike -> target [label="да"]; strike -> end [label=" отменена",minlen=3];
target -> accept [label="да"]; target -> end [label="нет",minlen=2];
accept -> hp [label="да"]; accept -> reject [label="нет"]; reject -> end;
hp -> dead; dead -> die [label="да"]; dead -> inv [label="нет"];
die -> context; context -> xp [label="да"]; context -> other [label="нет"];
xp -> add [label="да"]; xp -> popup [label="нет"];
add -> threshold; threshold -> level [label="да"]; level -> evo; evo -> threshold;
threshold -> changed [label="нет"]; changed -> popup; popup -> other;
other -> success; inv -> success; success -> end;
}'''
(HERE/'04-activity.dot').write_text(activity,encoding='utf-8')
subprocess.run(['dot','-Tsvg',str(HERE/'04-activity.dot'),'-o',str(HERE/'04-activity.svg')],check=True)

# Sequence diagram. A single target is shown, with actual event/method names.
names=['Игрок','PlayerController','PlayerWeapon','Health (враг)','XpReward','PlayerAttributes','LevelProgression','PlayerEvolution']
xs=[107,305,503,701,899,1097,1295,1493]
parts=[]
def add(s): parts.append(s)
def txt(x,y,s,anchor='middle',size=14,weight='normal',color='#25354a'):
    add(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-size="{size}" font-weight="{weight}" fill="{color}">{h(s)}</text>')
def line(x1,y1,x2,y2,dash=False,arrow=False):
    a=' stroke-dasharray="6 5"' if dash else ''
    b=' marker-end="url(#arrow)"' if arrow else ''
    add(f'<path d="M{x1} {y1} L{x2} {y2}" fill="none" stroke="#52677b" stroke-width="1.5"{a}{b}/>')
def message(i,j,y,label,ret=False):
    a,b=xs[i],xs[j]
    if i==j:
        add(f'<path d="M{a} {y} h57 v20 h-57" fill="none" stroke="#52677b" stroke-width="1.5" marker-end="url(#arrow)"/>')
        txt(a+9,y-7,label,'start',12)
    else:
        line(a,y,b,y,ret,True); txt((a+b)/2,y-8,label,size=12)
def note(y,label):
    add(f'<rect x="22" y="{y-17}" width="1556" height="28" rx="4" fill="#eef4f7"/>')
    txt(36,y+2,label,'start',13,'bold','#31546b')
def section(x,y,w,height,label):
    add(f'<rect x="{x}" y="{y}" width="{w}" height="{height}" rx="5" fill="none" stroke="#8296a7" stroke-width="1.2"/>')
    add(f'<rect x="{x}" y="{y}" width="{min(w, 490)}" height="22" rx="3" fill="#e1ecf5"/>')
    txt(x+10,y+15,label,'start',12,'bold')
W,H=1600,1150
add(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family="DejaVu Sans, Arial, sans-serif" role="img" aria-label="Последовательность ближней атаки, смерти врага и получения опыта">')
add('<defs><marker id="arrow" markerWidth="8" markerHeight="8" refX="7" refY="4" orient="auto" markerUnits="strokeWidth"><path d="M0 0 L8 4 L0 8 z" fill="#52677b"/></marker></defs>')
add(f'<rect width="{W}" height="{H}" fill="white"/>')
txt(22,31,'Сценарий: ближняя атака → смерть врага → опыт', 'start',21,'bold')
for x,name in zip(xs,names):
    add(f'<rect x="{x-91}" y="48" width="182" height="36" rx="5" fill="#e1ecf5" stroke="#65798c"/>')
    txt(x,71,name,size=13,weight='bold')
    line(x,84,x,1124,True)
message(0,1,118,'ЛКМ')
message(1,2,154,'AttackRequested → TryAttack()')
section(419,177,1160,936,'alt  атака разрешена, ближнее оружие')
message(2,2,224,'BeginAttackMotion()')
note(266,'На кадре удара, если атака не прервана: PerformBasicAttack() → ApplyHits(); цель допустима и достижима.')
message(2,3,308,'TakeDamage(damage)')
section(620,332,945,70,'alt  урон отклонён')
message(3,2,382,'false',True)
section(620,415,945,672,'else  урон принят')
message(3,3,459,'Current = max(0, Current − amount)')
message(3,3,501,'Damaged, Changed')
section(642,530,902,464,'alt  Current == 0')
message(3,3,573,'Die(): IsDead = true')
message(3,4,611,'Died → Grant()')
section(815,632,715,346,'opt  GameBootstrap и PlayerAttributes существуют')
message(4,5,670,'AddXp(amount)')
section(1010,690,507,246,'opt  герой жив, amount > 0')
message(5,6,728,'AddXp(amount)')
section(1210,747,291,130,'loop  порог XP достигнут')
message(6,6,788,'Level++, UnspentPoints++')
message(6,5,821,'LeveledUp(level)')
message(5,7,853,'LeveledUp → OnLeveledUp() → UpdateStage()')
message(6,5,898,'Остаток XP сохранён',True)
message(5,5,924,'Changed')
message(4,4,954,'DamagePopups.Spawn(+XP)')
note(1015,'Если цель выжила: при необходимости Health включает таймер защиты. Другие подписчики Died обработаны синхронно.')
message(3,2,1054,'true',True)
message(2,2,1085,'Эффекты попадания')
txt(22,1130,'Если атака недоступна, она не запускается. Не показаны дальнобойная ветка и другие цели цикла ApplyHits.','start',12,color='#52677b')
add('</svg>')
(HERE/'03-sequence.svg').write_text('\n'.join(parts),encoding='utf-8')
