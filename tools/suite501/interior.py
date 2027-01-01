"""A coastal suite at dawn, looking north. No imported meshes or textures."""
shell=group('01 Architecture')
plaster=material('Limewash','d5cabb',texture='stone')
ivory=material('Porcelain','f2ede0',.23)
linen=material('Washed percale','eeeadd',.82,texture='cloth')
putty=material('Oatmeal flax','aa9580',.85,texture='cloth')
velvet=material('Juniper wool','305050',.87,texture='cloth')
bronze=material('Satin brass','be8e54',.31,.78)
graphite=material('Powder coat','242726',.39,.5)
oak=material('Fumed oak','704630',.43,texture='oak')
walnut=material('American walnut','503328',.42,texture='floor')
travertine=material('Honed limestone','c6b9a2',.49,texture='stone')
ochre=material('Saffron weave','b36335',.74,texture='cloth')
bulb=material('Lit opal','ffcc8a',glow=3)
floors=[material('Ash '+str(i),c,.44,texture='floor') for i,c in enumerate(['956747','895f42','a17352','956d51','855e46'])]
slab('Subfloor',(0,0,-.065),(6.6,7.2,.10),walnut)
for i in range(33):
    y=-3.6
    while y<3.59:
        length=min(3.6-y,1.85 if y>-3.6 else .64+(i*1.17)%1.65)
        slab('Staggered ash',(-3.2+i*.2,y+length/2,-.009),(.199,length-.001,.018),rng.choice(floors),.001)
        y+=length
for s in (-1,1):
    slab('Plaster return',(3.36*s,0,1.55),(.12,7.2,3.1),plaster)
    slab('Shadow base',(3.28*s,0,.052),(.04,7.2,.104),oak)
    slab('Window jamb',(2.9*s,3.65,1.55),(.82,.14,3.1),plaster)
    slab('Curtain recess',(s*3.12,0,2.99),(.36,7.2,.22),plaster)
# Entry, return wall, open luggage bench and built-in hanging cabinet.
slab('Entry jamb',(.86,-3.54,1.18),(1.31,.113,2.36),oak,.012)
slab('Reveal',(.86,-3.477,1.141),(1.196,.019,2.282),graphite,.004)
slab('Entry leaf',(.86,-3.449,1.134),(1.16,.048,2.268),walnut,.009)
for z in (.19,1.84):
    slab('Inlay',(.86,-3.422,z),(1.136,.007,.009),bronze)
slab('Card reader',(1.28,-3.408,1.089),(.098,.032,.285),graphite,.012)
rod('Handle stud',(1.28,-3.397,1.017),(1.28,-3.324,1.017),.022,bronze)
rod('Lever',(1.28,-3.324,1.017),(1.10,-3.324,1.017),.015,bronze)
slab('Wardrobe carcass',(-1.55,-3.24,1.42),(2.839,.69,2.84),walnut,.018)
for i in range(4):
    x=-2.61+i*.706
    slab('Shaker stile',(x,-2.882,1.44),(.7,.044,2.72),oak,.01)
    slab('Recessed panel',(x,-2.854,1.45),(.61,.022,2.61),walnut,.009)
    grip=x+(.241 if i%2==0 else -.241)
    rod('Closet handle',(grip,-2.788,.929),(grip,-2.788,1.395),.012,bronze)
    for z in (.963,1.36):
        rod('Return',(grip,-2.847,z),(grip,-2.788,z),.009,bronze)
slab('Luggage bench',(2.478,-3.123,.402),(1.342,.68,.103),oak,.023)
for x in (1.91,3.038):
    slab('Luggage support',(x,-3.123,.2),(.082,.621,.4),walnut)
for j in range(7):
    slab('Rub strip',(1.94+.18*j,-3.123,.455),(.055,.64,.012),graphite)
slab('Carry on',(2.48,-3.1,.59),(.724,.438,.262),velvet,.076)
slab('Zipper',(2.48,-3.1,.593),(.73,.446,.019),graphite,.007)
stroke('Carry handle',[(2.39,-2.874,.59),(2.4,-2.81,.6),(2.56,-2.81,.6),(2.57,-2.874,.59)],.014,graphite)
slab('Entrance wall',(0,-3.66,1.55),(6.72,.125,3.1),plaster)
slab('Ceiling',(0,0,3.16),(6.6,7.2,.12),plaster)
slab('Pelmet',(0,3.07,2.97),(6.6,.20,.26),plaster,.012)
for x in (-2.49,-.83,.83,2.49):
    slab('Thermal mullion',(x,3.57,1.49),(.046,.10,2.98),graphite)
for z in (.04,2.49,2.92):
    slab('Rail',(0,3.57,z),(5.04,.10,.055),graphite)
for x in (-.79,.79):
    for z in (.94,1.16):
        rod('Pull stud',(x,3.55,z),(x,3.445,z),.012,bronze)
    rod('Pull',(x,3.445,.89),(x,3.445,1.21),.013,bronze)
slab('Terrace',(0,4.4,-.096),(6.6,1.72,.16),travertine)
for i in range(51):
    rod('Picket',(-3+i*.12,5.14,0),(-3+i*.12,5.14,.99),.010,graphite,n=10)
slab('Balustrade',(0,5.14,1.015),(6.24,.052,.05),walnut,.012)
for s in (-1,1):
    def drape(u,v):
        a=15*pi*u+.25*sin(v*6+u*5)
        return (s*(1.77+u*1.46+.145*v-.058*cos(v*pi*1.6)),3.29+.080*cos(a)+.02*sin(4*a-2*v),
                .024+.018*cos(a)*cos(a)+2.94*v)
    o=surface('Pleated linen',159,36,drape,linen)
    o.modifiers.new('Hem','SOLIDIFY').thickness=.003
wall=group('02 Bed and reading lights')
slab('Timber lining',(-3.255,.12,1.46),(.09,5.28,2.92),walnut)
for i in range(74):
    slab('Fluted walnut',(-3.186,-2.43+i*.07,1.46),(.064,.044,2.92),oak,.009)
slab('Headboard backing',(-3.09,.1,.87),(.17,4.43,1.33),graphite,.038)
for i in range(6):
    slab('Channel upholstery',(-2.97,-1.71+.725*i,.88),(.16,.719,1.255),velvet,.061)
slab('Brass pencil line',(-2.974,.10,1.53),(.088,4.37,.012),bronze)
for y in (-1.51,1.71):
    slab('Floating bedside',(-2.61,y,.482),(.62,.77,.24),oak,.022)
    slab('Stone shelf',(-2.61,y,.619),(.65,.8,.04),travertine,.012)
    slab('Drawer face',(-2.291,y,.48),(.022,.733,.19),walnut)
    rod('Drawer pull',(-2.254,y-.1,.527),(-2.254,y+.1,.527),.009,bronze)
    rod('Fabric flex',(-2.53,y,1.64),(-2.53,y,3.03),.006,graphite)
    rod('Drop cap',(-2.53,y,1.6),(-2.53,y,1.79),.035,bronze)
    ell('Opal pendant',(-2.53,y,1.49),(.135,.135,.135),bulb)
    light('Reading wash',(-2.45,y,1.31),(0,0,0),15,'ffbd73',.14,'POINT')
    slab('Dimmer plate',(-2.876,y,.926),(.023,.24,.095),graphite,.008)
    for j in (-1,1):
        rod('Brass switch',(-2.875,y+j*.05,.93),(-2.851,y+j*.05,.93),.023,bronze)
# Framed abstract marquetry, inset into the slatted wall.
slab('Floating frame',(-3.106,.1,2.20),(.06,2.02,.98),bronze,.008)
slab('Gesso',(-3.067,.1,2.20),(.02,1.974,.933),linen)
rod('Disc',(-3.055,-.25,2.32),(-3.045,-.25,2.32),.216,ochre,n=96)
for i,m in enumerate([putty,velvet,walnut]):
    def relief(u,v):
        local=.36+.13*sin(6*u+2*i)+.035*cos(11*u+i)-.083*i
        return -3.04+i*.007,-.876+u*1.952,1.758+local*v
    surface('Cut paper',100,2,relief,m)
slab('Woven rug',(-.95,.12,.011),(4.14,4.01,.022),putty,.01)
for d in (.12,.147,.23):
    for s in (-1,1):
        slab('Rug border',(-.95+s*(2.07-d),.12,.023),(.013,4.01-2*d,.002),velvet,.0005)
        slab('Rug border',(-.95,.12+s*(2.005-d),.023),(4.14-2*d,.013,.002),velvet,.0005)
slab('Recessed bed plinth',(-1.86,.1,.128),(1.83,1.72,.21),walnut,.045)
slab('Bed surround',(-1.76,.1,.286),(2.25,2.16,.25),velvet,.066)
slab('Fitted sheet',(-1.77,.1,.493),(2.20,2.03,.253),linen,.094)

def pillow(at,half,rotation,mat):
    def form(u,v):
        a=tau*u
        t=(v-.5)*(pi-.003)
        x=signed(cos(a),.42)*signed(cos(t),.61)
        y=signed(sin(a),.42)*signed(cos(t),.61)
        puffs=1+.12*cos(y*24+x*3)*abs(x)**7+.09*sin(x*18)*abs(y)**7
        return half[0]*x,half[1]*y,half[2]*sin(t)*puffs
    o=surface('Feather bolster',72,33,form,mat,True,True)
    o.location=at
    o.rotation_euler=rotation
    edge=stroke('Piped edge',[form(i/64,.5) for i in range(65)],.003,mat)
    edge.parent=o
for i in (-1,1):
    pillow((-2.62,.1+i*.49,.786),(.327,.466,.113),(0,.54,i*.053),linen)
    pillow((-2.36,.098+i*.495,.707),(.281,.454,.105),(0,.26,-i*.08),linen)
pillow((-2.118,.22,.836),(.17,.49,.104),(.1,.96,-.15),ochre)

def draped(u,v):
    a=u*1.86
    b=(v-.5)*2.67
    foot=max(0,a-1.53)
    side=max(0,abs(b)-.96)
    ridge=exp(-((a-.20-.115*cos(3*b))/.115)**2)
    x=-2.23+min(a,1.53)+.09*(1-exp(-foot*21))+.086*sin(b*3)*exp(-a*3)
    y=.1+copysign(min(.96,abs(b))+.10*(1-exp(-side*20)),b)
    h=.705+.093*ridge-.97*sqrt(side**2+foot**2)
    h+=.017*sin(8*a+3*b)*cos(8*b-a)+.011*cos(15*a+9*b)+.006*sin(27*b+sin(12*a))
    h+=.014*sin(23*a+sin(14*b))*exp(-a)
    return x+.011*sin(23*b)*foot*3+foot*.19,y+.02*sin(18*a+b)*side*3+copysign(side*.26,b),h
duvet=surface('Down quilt',136,169,draped,linen)
duvet.modifiers.new('Loft','SOLIDIFY').thickness=.042
bevel(duvet,.016)
def throw(u,v):
    x,y,z=draped(.53+.33*u+.027*sin(5*v),v)
    return x+.03*u,y+(v-.5)*.031,z+.035+.011*sin(18*u+v*4)
runner=surface('Folded herringbone',55,150,throw,velvet)
runner.modifiers.new('Wool edge','SOLIDIFY').thickness=.012
for u in (.08,.112,.91,.93):
    stroke('Woven stripe',[Vector(throw(u,j/90))+Vector((0,0,.002)) for j in range(91)],.003,putty)

desk=group('03 Writing desk and lounge')
slab('Desk top',(2.87,.15,.786),(.78,2.69,.052),walnut,.016)
for y in (-1.09,1.39):
    slab('Trestle',(2.86,y,.39),(.69,.07,.768),oak,.01)
    slab('Brass foot',(2.86,y,.033),(.702,.079,.066),bronze)
slab('Mirror rim',(3.25,.1,1.745),(.071,1.68,1.41),bronze,.035)
mirror=material('Mirror','d1d7d9',.065,1)
slab('Smoked glass',(3.205,.1,1.745),(.026,1.646,1.375),mirror,.01)
for i in range(4):
    slab('Guidebook',(2.82,.96,.836+i*.034),(.31,.224,.032),[linen,velvet,ochre,oak][i],.006,(0,0,.083*i))
for s in (-1,1):
    for t in (-1,1):
        rod('Splayed leg',(2.09+s*.263,.07+t*.236,.024),(2.09+s*.172,.07+t*.168,.447),.018,oak,.033)
slab('Chair seat',(2.09,.07,.457),(.564,.584,.113),ochre,.052)
def shell_curve(u,v):
    a=(u-.5)*3.28
    return 2.09-(.252+.073*v)*cos(a),.07+.303*sin(a),.445+v*(.29+.17*cos(a))
back=surface('Bent upholstered shell',66,16,shell_curve,ochre)
back.modifiers.new('Upholstery','SOLIDIFY').thickness=.05
bevel(back,.02)
rod('Coffee cup',(2.73,-.54,.814),(2.73,-.54,.93),.041,ivory,.055)
rod('Espresso',(2.73,-.54,.93),(2.73,-.54,.931),.05,walnut)
stroke('Cup handle',[(2.73,-.584,.909),(2.73,-.634,.871),(2.73,-.58,.836)],.009,ivory)
rod('Lamp base',(2.86,-.9,.81),(2.86,-.9,.84),.124,graphite)
rod('Lamp standard',(2.86,-.9,.83),(2.86,-.9,1.33),.014,bronze)
rod('Lamp shade',(2.86,-.9,1.23),(2.86,-.9,1.42),.177,putty,.114)
light('Task light',(2.86,-.9,1.203),(2.81,-.9,.82),17,'ffc776',.19)
leaf=material('Bay foliage','3d6239',.47)
leaf2=material('Bay new shoots','799354',.49)
loft('Stoneware',[(.01,.169,.169,2.57,2.41),(.03,.175,.175,2.57,2.41),
    (.37,.234,.234,2.57,2.41),(.444,.22,.22,2.57,2.41)],travertine)
for j in range(19):
    a=j*2.399
    radial=Vector((cos(a),sin(a),0))
    perp=Vector((-sin(a),cos(a),0))
    root=Vector((2.57,2.41,.426))
    end=root+radial*rng.uniform(.08,.39)+Vector((0,0,rng.uniform(.46,1.39)))
    stroke('Stem',[root,(root+end)*.5-.05*radial,end],.007,leaf,[1,.85,.48])
    def foliage(u,v):
        return end+radial*.38*v+perp*((u-.5)*.21*sin(pi*v)**.65)+Vector((0,0,.21*sin(v*pi*.94)-.08*v+.042*abs(u-.5)))
    surface('Lance leaf',9,26,foliage,leaf if j%4 else leaf2)
world=group('04 Breakwater and bay')
sea=material('Bay','124653',.22,texture='sea')
slab('Water',(0,520,-17),(1700,1040,.4),sea,0)
for k in range(3):
    paint=material('Haze '+str(k),['243f46','476166','698084'][k],.92)
    def hill(u,v):
        x=(u-.5)*960
        d=abs(x+45)
        roll=sin(x*.024+k)*10+5*cos(x*.074-2*k)+sin(x*.16)+.36*sin(x*.41)
        z=(1-exp(-(max(0,d-28+6*k)/73)**2))*(20+7*k+roll)
        return x,140+k*85+v*46,-17.5+z*sin(pi*v)**.81
    surface('Island chain',640,26,hill,paint)
scene.world=bpy.data.worlds.new('Morning')
scene.world.use_nodes=True
nodes=scene.world.node_tree.nodes
sky=nodes.new('ShaderNodeTexSky')
sky.sun_elevation=.41
sky.sun_rotation=2.4
scene.world.node_tree.links.new(sky.outputs[0],nodes['Background'].inputs[0])
nodes['Background'].inputs[1].default_value=.17
lights=group('05 Daylight')
light('Sun',(2.8,7,3.8),(-.4,-.8,0),4.2,'ffdeaf',.055,'SUN')
light('Sky bounce',(0,3.42,2.2),(-.6,-.9,1.1),395,'d8efff',4.36)
light('Wall bounce',(1.64,-2.67,2.46),(-.65,.33,1.14),94,'ffecd6',3)
cameras={
    'suite':view('Entry',(1.91,-3.18,1.44),(-.46,.72,1.26),22),
    'reverse':view('Bedside',(-2.09,-2.74,1.18),(1.18,1.36,1.17),24),
    'portrait':view('Portrait',(1.02,-1.56,1.63),(.36,.60,1.55),74),
    'cloth':view('Textiles',(-.76,-1.85,1.19),(-2.01,.31,.73),46)
}
