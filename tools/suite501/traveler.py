"""New adult traveler study. Face and body in local coordinates facing -Y."""
actor=group('06 Traveler')
skin=material('Skin','c28868',.52,texture='skin')
skin.node_tree.nodes.get('Principled BSDF').inputs['Subsurface Weight'].default_value=.075
lip=material('Lip','99594c',.51)
crease=material('Crease','6a382d')
lashes=material('Lash','321d19')
eye=material('Sclera','ddcfc1',.3)
iris=material('Iris','55372c',.32)
pupil=material('Pupil','18100c',.22)
hair=material('Chestnut','231a18',.46)
locks=[material('Lock '+str(i),h,.46) for i,h in enumerate(['372723','261c1a','30231d','49312a'])]
cotton=material('Indigo jersey','29444e',.78,texture='cloth')
rib=material('Rib collar','182e34',.81,texture='cloth')
denim=material('Twill','77634e',.74,texture='cloth')
seam=material('Lapped seams','574b40',.67,texture='cloth')
leather=material('Vachetta','583526',.42,texture='stone')
sole=material('Outsole','282421',.64)
laces=material('Cord','b3976f',.79)
canvas=material('Waxed canvas','6f5736',.56,texture='cloth')
steel=material('Brushed steel','a69e8b',.31,.85)
# z, half width, depth radius, lateral and sagittal centre
face_rows=[(1.509,.019,.031,0,-.061),(1.516,.042,.060,0,-.038),
    (1.537,.060,.078,0,-.020),(1.56,.069,.087,0,-.009),(1.59,.073,.092,0,-.002),
    (1.615,.078,.097,0,.001),(1.64,.076,.099,0,.006),(1.666,.079,.101,0,.005),
    (1.699,.078,.097,0,.008),(1.726,.067,.082,0,.011),(1.747,.044,.054,0,.009),(1.755,.005,.009,0,.004)]

def bell(x,w):
    return exp(-(x/w)**2)

def sculpt(x,y,z,a):
    if y>=-.022:
        return x,y,z
    u=abs(x)
    cheek=.0045*bell(u-.046,.026)*bell(z-1.607,.024)
    # Lower lid roll, tear trough and the hollow below the cheekbone.
    cheek+=.0011*bell(u-.033,.017)*bell(z-1.624,.0038)
    cheek-=.00055*bell(u-.029,.014)*bell(z-1.619+.17*(u-.029),.004)
    cheek-=.0025*bell(u-.051,.016)*bell(z-1.571,.024)
    orbit=.0058*bell(u-.032,.020)*bell(z-1.632,.015)
    brow=.006*bell(u-.033,.031)*bell(z-1.652,.011)
    nose=(.014*bell(z-1.612,.033)+.019*bell(z-1.596,.012))*bell(x,.010)
    nose+=.012*bell(u-.011,.007)*bell(z-1.59,.006)
    nose-=.0032*bell(u-.009,.0045)*bell(z-1.587,.003)
    nose+=.002*bell(x,.0038)*bell(z-1.586,.005)
    mouth=.006*bell(x,.03)*bell(z-1.565,.013)
    mouth+=.0015*bell(u-.004,.0026)*bell(z-1.577,.006)
    mouth-=.0013*bell(u-.021+.36*(z-1.574),.004)*bell(z-1.577,.012)
    jaw=.006*bell(x,.024)*bell(z-1.53,.012)
    return x,y+(orbit-cheek-brow-nose-mouth-jaw)*min(1,(-y-.022)/.035),z

def sample_face(z):
    lo,hi=next((p,q) for p,q in zip(face_rows,face_rows[1:]) if p[0]<=z<=q[0])
    # Hermite interpolation keeps the jaw and cheek tangent continuous.
    i=face_rows.index(lo)
    p=face_rows[max(0,i-1)]
    q=face_rows[min(len(face_rows)-1,i+2)]
    dz=hi[0]-lo[0]
    t=(z-lo[0])/dz
    return [a+(b-a)*t*t*(3-2*t)+dz*t*(1-t)*(
        (1-t)*(b-c)/(hi[0]-p[0])-t*(d-a)/(q[0]-lo[0]))
        for a,b,c,d in zip(lo,hi,p,q)]
def face_y(x,z):
    _,w,d,_,y=sample_face(z)
    return sculpt(x,y-d*max(0,1-(abs(x)/w)**2.48)**(1/2.48),z,0)[1]
loft('Face', [sample_face(1.509+i*.002) for i in range(124)],skin,64 if 'campaign' in args else 112,.806,sculpt,0 if 'campaign' in args else 1)
loft('Neck',[(1.354,.087,.073,0,.019),(1.419,.064,.067,0,.014),(1.477,.044,.051,0,.009),
    (1.55,.053,.057,0,.012),(1.60,.054,.046,0,.017)],skin)
for s in (-1,1):
    ell('Ear',(s*.077,.001,1.604),(.014,.019,.033),skin,(.18,s*.18,0))
    ell('Concha',(s*.086,-.009,1.605),(.006,.01,.021),lip)
    stroke('Helix',[(s*.087,-.016,1.588),(s*.09,-.019,1.624),(s*.085,-.006,1.636),
                    (s*.086,.012,1.616),(s*.084,.003,1.585)],.0034,skin)
    ell('Nostril',(s*.009,-.1097,1.5877),(.004,.002,.00165),crease,(0,0,s*.32))
    # Almond eye patch hugs the socket, with upper lid occluding the iris.
    def eyelid(t,upper):
        x=.032+t*.0154
        z=1.631+.0022*t+(.0048 if upper else -.0037)*(1-t*t)
        return s*x,face_y(x,z)-.0018,z
    def white(u,v):
        t=u*2-1
        x,_,z=Vector(eyelid(t,False)).lerp(Vector(eyelid(t,True)),v)
        return x,face_y(x,z)-.0017-.007*(1-t*t)*sin(pi*v),z
    surface('Eye',33,16,white,eye)
    for radius,mat,bias in [(.0053,iris,.0003),(.0027,pupil,.00055)]:
        def disk(u,v):
            x=s*(.032+radius*u*cos(tau*v))
            z=1.632+radius*u*sin(tau*v)
            t=(abs(x)-.032)/.0154
            l,h=eyelid(t,False)[2],eyelid(t,True)[2]
            z=max(l,min(z,h))
            return x,white(.5+t*.5,(z-l)/(h-l))[1]-bias,z
        surface('Iris',9,37,disk,mat)
    for upper in (False,True):
        pts=[eyelid(i*.125-1,upper) for i in range(17)]
        stroke('Lid',pts,.00165 if upper else .00125,skin)
        if upper:
            stroke('Lashes',[(x,y-.0015,z-.0004) for x,y,z in pts],.00062,lashes)
            stroke('Lid crease',[(x,face_y(x,z+.004)-.0003,z+.004) for x,y,z in pts[2:-2]],.00046,lip)
    brow=[]
    for j in range(10):
        t=j/9
        x=s*(.012+.046*t)
        z=1.648+.006*sin(t*pi*.96)-.002*t
        brow.append((x,face_y(x,z)-.001,z))
    stroke('Brow',brow,.0028,hair,[.44,.9,1,1,1,.96,.82,.69,.38,.035])
    for j in range(19):
        x=s*(.014+j*.0021)
        z=1.648+.005*sin(j/19*pi)
        stroke('Brow strand',[(x,face_y(x,z)-.002,z-.002),(x+s*.004,face_y(x+s*.004,z)-.003,z+.003)],.00046,hair,[1,.15])

def lips(u,v):
    t=u*2-1
    x=t*.024
    z=1.564+.0018*t*t+.00085*bell(abs(t)-.25,.22)-.00045*bell(t,.12)+(v-.5)*(.008+.003*bell(abs(t)-.26,.19))*(1-t*t)
    return x,face_y(x,z)-(.001+.0028*bell(v-.73,.22)+.0033*bell(v-.28,.24))*(1-t*t),z
surface('Lips',43,13,lips,lip)
stroke('Lip line',[(x,y-.00068,z) for x,y,z in (lips(i/24,.52) for i in range(25))],.00064,crease)
# Pigmentation follows jawline instead of hiding the cheeks behind a separate shell.
tree=skin.node_tree
face_tone=tree.nodes.new('ShaderNodeMixRGB')
face_tone.inputs[2].default_value=rgb('533d36')
attr=tree.nodes.new('ShaderNodeAttribute')
attr.attribute_name='Stubble'
base=tree.nodes.get('Principled BSDF').inputs['Base Color']
tree.links.new(base.links[0].from_socket,face_tone.inputs[1])
tree.links.new(attr.outputs['Fac'],face_tone.inputs[0])
tree.links.new(face_tone.outputs[0],base)
face=bpy.data.objects['Face'].data
tone=face.attributes.new('Stubble','FLOAT','POINT')
for vertex in face.vertices:
    x,y,z=vertex.co
    line=1.553+.065*(abs(x)/.08)**3
    mask=max(0,min(1,(line-z)*60))+.36*bell(z-1.577,.008)*bell(x,.029)
    tone.data[vertex.index].value=mask*(.27+rng.random()*.17)
# Swept crop with layered, individually tapered guide curves.
def scalp(u,v):
    a=tau*u
    base=1.613-.067*sin(a)-.016*bell(abs(cos(a))-.94,.084)
    t=v*pi*.499
    z=base+(1.772-base)*sin(t)
    taper=cos(t)**.85
    _,w,d,_,y=sample_face(max(1.51,min(1.753,z-.018)))
    return ((w+.009)*signed(cos(a),.79)*taper**.14, y+(d+.01)*signed(sin(a),.79)*taper**.14,z)
surface('Hairline',100,32,scalp,hair,True)
# Close the tiny opening at the crown without capping the rim across the forehead.
def crown(u,v):
    x,y,z=scalp(u,1)
    return x*(1-v),y*(1-v)+.006*v,z+.001*v
surface('Hair cap',100,3,crown,hair,True)
for j in range(200):
    a=rng.random()
    y=sin(tau*a)
    t=rng.uniform(.02,.51)
    sweep=.066 if cos(a*tau)>0 else -.054
    pts=[]
    for i in range(6):
        k=i/5
        p=Vector(scalp(a+sweep*k,t+(1-t)*k))
        p.z+=.012*sin(k*pi)
        pts.append(p)
    stroke('Crown',pts,rng.uniform(.002,.0053),rng.choice(locks),[.15,.82,1,.95,.7,.1])
for j in range(95):
    t=rng.random()
    x=-.077+.146*t
    z=1.676+.014*sin(pi*t)+rng.uniform(-.009,.011)
    depth=-.106+.044*(2*t-1)**2
    pts=[(x-.012,depth,z-.033*(1-t)),(x-.006,depth-.005,z+.012),
         (x*.80+.02,depth+.017,1.724+.011*sin(t*pi)),(x*.65+.019,-.036,1.761+.014*sin(t*pi)),
         (x*.48+.009,.037,1.748)]
    stroke('Fringe',pts,rng.uniform(.002,.0063),rng.choice(locks),[.035,.73,1,.99,.16])
# Garment folds are modelled around stress bands at the belt, knees and elbows.
def fabric(x,y,z,a):
    band=bell(z-1.025,.075)+.39*bell(z-1.26,.136)
    d=band*(.015*sin(95*z+4*sin(a*2))+.003*cos(144*z+7*a))
    return x+d*cos(a),y+d*sin(a),z+.009*sin(a*3)*band
loft('Henley',[(.895,.178,.123,0,0),(.909,.188,.124,0,0),(.942,.186,.13,0,0),(.958,.181,.134,0,0),
    (1.004,.176,.117,0,0),(1.032,.151,.099,0,0),(1.062,.146,.103,0,0),
    (1.107,.153,.103,0,0),(1.18,.16,.106,0,0),(1.261,.19,.121,0,0),
    (1.322,.207,.122,0,0),(1.38,.215,.111,0,0),(1.412,.189,.099,0,.005),
    (1.44,.119,.08,0,.009),(1.454,.07,.063,0,.009)],cotton,64,.86,fabric,2)
loft('Crew rib',[(1.424,.101,.076,0,.004),(1.446,.092,.075,0,.006),(1.46,.074,.065,0,.009)],rib,48)
stroke('Placket',[(0,-.068,1.439),(0,-.103,1.371),(0,-.121,1.31)],.012,rib)
for y,z in [(-.095,1.402),(-.114,1.363),(-.13,1.323)]:
    rod('Horn button',(0,y,z),(0,y-.005,z),.006,walnut)
loft('Trouser yoke',[(.806,.148,.079,0,.01),(.849,.179,.109,0,.007),(.91,.177,.108,0,0),
    (.987,.157,.097,0,0)],denim,44,.82)
for s in (-1,1):
    def leg(x,y,z,a):
        band=bell(z-.157,.086)+bell(z-.515,.083)+.48*bell(z-.774,.14)
        d=band*(.011*sin(z*104+2*sin(3*a))+.007*cos(z*73+4*a))
        return x+d*cos(a),y+d*sin(a),z+.004*sin(4*a)*band
    def sections(rows):
        return [(z,w,d,s*x,y) for z,w,d,x,y in rows]
    loft('Field trousers',sections([(.12,.067,.067,.126,.012),(.143,.074,.077,.126,.011),
        (.178,.071,.07,.125,.017),(.204,.067,.065,.124,.018),(.245,.064,.068,.123,.014),
        (.346,.074,.086,.116,.015),(.421,.072,.077,.108,-.002),(.464,.069,.075,.107,-.018),
        (.492,.075,.091,.106,-.019),(.52,.073,.077,.106,-.023),(.545,.078,.079,.106,-.021),
        (.61,.082,.09,.098,-.013),(.734,.091,.108,.094,0),(.802,.096,.11,.089,.003),
        (.868,.094,.102,.084,.012),(.909,.083,.089,.083,.015)]),denim,40,.86,leg)
    stroke('Outseam',[(s*x,y,z) for x,y,z in [(.193,.015,.145),(.188,.015,.28),(.181,.01,.39),
        (.18,-.012,.505),(.179,-.005,.593),(.181,.004,.732),(.181,.011,.855)]],.0023,seam)
    slab('Gusset pocket',(s*.175,.002,.697),(.026,.137,.164),denim,.011)
    slab('Pocket flap',(s*.19,-.002,.761),(.012,.148,.047),seam,.005)
    for z0,z1,m in [(.004,.037,sole),(.037,.048,leather)]:
        loft('Boot welt',sections([(z0,.074,.145,.126,-.063),(z1,.074,.145,.126,-.063)]),m,40,.72,sub=0)
    loft('Lace boot',sections([(.041,.073,.143,.126,-.062),(.075,.072,.138,.126,-.064),
        (.094,.069,.129,.126,-.056),(.112,.063,.081,.126,-.002),(.183,.066,.066,.126,.01)]),leather,36,.76)
    for j in range(5):
        y=-.125+.014*j
        z=.099+.007*j
        stroke('Boot laces',[(s*.126-.031,y,z+.002),(s*.126,y+.006,z+.011),(s*.126+.031,y+.012,z+.008)],.0023,laces)
    loft('Sleeve',sections([(1.113,.058,.06,.264,-.034),(1.154,.061,.068,.263,-.026),
        (1.164,.071,.069,.261,-.026),(1.179,.059,.06,.26,-.018),(1.19,.067,.068,.257,-.016),(1.23,.061,.073,.24,0),(1.33,.068,.079,.216,.005),
        (1.391,.071,.08,.173,0),(1.416,.047,.063,.144,.003)]),cotton,36)
    loft('Rolled cuff',sections([(1.092,.058,.061,.265,-.04),(1.10,.062,.066,.265,-.036),
        (1.135,.063,.065,.264,-.03),(1.149,.059,.062,.264,-.029)]),rib,32)
    loft('Forearm',sections([(.797,.025,.04,.271,-.113),(.822,.029,.043,.272,-.11),
        (.842,.03,.038,.274,-.105),(.87,.035,.041,.275,-.1),
        (.965,.043,.051,.276,-.078),(1.041,.052,.057,.273,-.053),(1.122,.054,.057,.262,-.026)]),skin)
    loft('Palm',sections([(.745,.018,.033,.267,-.117),(.779,.027,.044,.27,-.116),
        (.808,.029,.045,.271,-.112),(.828,.029,.041,.273,-.109),(.848,.028,.036,.274,-.104)]),skin)
    for i in range(4):
        x=s*.268
        y=-.146+i*.019
        z=.677+[.008,0,.006,.023][i]
        stroke(('Index','Middle','Ring','Little')[i],[(x,y,.774),(x+s*.002,y,.734),(x-s*.011,y,z+.018),
            (x-s*.028,y-.002,z)],.0096-.00044*i,skin,[1.09,1,.93,.64])
    stroke('Thumb',[(.269*s,-.135,.813),(.251*s,-.157,.789),(.233*s,-.172,.754),
                    (.23*s,-.17,.738)],.014,skin,[1.35,1.18,.86,.56])
    # The harness rests on the shoulder rather than extending through the arm.
    stroke('Harness',[(s*.135,.152,1.25),(s*.142,.088,1.396),(s*.131,.004,1.43),
        (s*.133,-.098,1.373),(s*.145,-.099,1.258),(s*.167,-.024,1.137),(s*.15,.135,1.085)],.014,canvas)
    slab('Slider',(s*.144,-.116,1.284),(.048,.014,.038),graphite,.006)
rod('Watch strap',(-.275,-.10,.869),(-.275,-.096,.896),.042,leather)
rod('Watch casing',(-.304,-.098,.881),(-.322,-.098,.881),.024,steel)
rod('Watch glass',(-.322,-.098,.881),(-.324,-.098,.881),.02,graphite)
loft('Daypack',[(.966,.116,.06,0,.168),(.986,.166,.088,0,.17),(1.067,.179,.097,0,.171),
    (1.14,.167,.088,0,.171),(1.223,.183,.098,0,.17),(1.334,.177,.093,0,.171),
    (1.384,.161,.085,0,.169),(1.429,.11,.061,0,.168)],canvas,48,.53)
stroke('Pack loop',[(-.049,.163,1.406),(-.048,.154,1.458),(.05,.154,1.458),(.049,.163,1.406)],.009,leather)
stroke('Beading',[(-.145,.251,1.119),(-.143,.246,1.297),(-.12,.242,1.372),
    (0,.239,1.408),(.124,.246,1.375),(.147,.247,1.28),(.145,.251,1.14)],.005,leather)
slab('Map pocket',(0,.259,1.113),(.29,.075,.19),leather,.035)
slab('Storm flap',(0,.251,1.327),(.334,.069,.126),canvas,.033)
for s in (-1,1):
    slab('Strap',(s*.095,.293,1.21),(.028,.013,.282),leather,.005)
    stroke('Buckle',[(s*.095+x,.305,1.236+z) for x,z in [(-.02,-.023),(-.02,.023),(.02,.023),(.02,-.023),(-.02,-.023)]],.0035,bronze)
    for i in range(4):
        rod('Eyelet',(s*.095,.298,1.14+i*.017),(s*.095,.302,1.14+i*.017),.0028,sole,n=10)
    for t in (-1,1):
        stroke('Topstitch',[(s*.095+t*.011,.3,1.08),(s*.095+t*.011,.301,1.215),
               (s*.095+t*.011,.3,1.348)],.00074,laces)
if 'campaign' in args:
    include('parts')
else:
    include('skeleton')
