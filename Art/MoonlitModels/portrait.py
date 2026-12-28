"""Mio facial sculpt. Dimensions below in mm, measured from chin."""
from studio import *
from scipy.interpolate import PchipInterpolator
import numpy as np

def pigment(name,rough):
    m=mat(name,'ffffff',rough)
    tree=m.node_tree
    node=tree.nodes.new('ShaderNodeVertexColor')
    node.layer_name='Tint'
    node.location=(-400,220)
    tree.links.new(node.outputs[0],tree.nodes.get('Principled BSDF').inputs['Base Color'])
    return m

def sculpt_face(skin,ear,brass):
    complexion=pigment('Mio | skin and lips',.5)
    sclera=pigment('Mio | cornea',.24)
    lashes=mat('Brown black','2a1718',.56)
    brow=mat('Walnut','54342b',.65)
    glint=mat('Catchlight','fff5df',.18,0,.65)
    # Mandible, cheeks, temple, cranium. Separate front and occipital depths.
    form=np.array([
        [0,5,55,43],[3,16,68,31],[9,28,74,14],[18,40,75,-12],
        [27,47.5,76,-40],[40,55.8,78,-62],[59,61,78,-77],[78,66,76,-86],
        [91,68,76,-90],[105,68,76,-93],[116,68,79,-94],[130,69,79,-93],
        [151,70,76,-88],[170,68,67,-80],[191,55,48,-64],[207,24,16,-32],[210,4,-4,-12]])
    curve=PchipInterpolator(form[:,0],form[:,1:])
    def blend(a,b,t): return tuple(f+(g-f)*min(1,max(0,t)) for f,g in zip(a,b))
    tones={v:rgb(v) for v in ['cf906f','b35044','894744','f3b488','4c2626','ae534d','c86a60','441f1c','e4d4c6','5f828f','21212a','182639','83a9b5','905a4d']}
    def mix(c,code,t): return blend(c,tones[code],t)
    def eye(dx):
        w=(dx-31)/15.4
        gap=max(0,1-w*w)**.83
        mid=100.5+1.28*w
        return mid+gap*(5.2-w),mid-gap*3.94
    def globe(x,z):
        return 75.4-.022*(x-27)**2-.032*(z-101)**2
    def face(x,z,f):
        x=abs(x)
        def g(a,b,w,h): return exp(-((x-a)/w)**2-((z-b)/h)**2)
        d=f+4.4*g(38,81,22,17)+2.4*g(47,90,13,10)-2.4*g(48,57,14,20)
        d+=3.4*g(26,116,22,8)-6.3*g(30,101,21,11)-2*g(16,101,8,12)
        d+=2.8*g(0,13,18,11)-1.4*g(0,26,18,5)+3.6*g(0,43,26,16)
        # Glabella, dorsal line, ball, alar wings, columella and nostril recesses.
        d+=5.5*g(0,101,9,23)+12*g(0,81,8,17)+11.2*g(0,69,9.3,7.4)
        d+=9.6*g(11,66,5.1,5.2)+6*g(0,63,4.1,4.6)-5*g(7.7,63.5,3.7,1.9)
        d-=2.1*g(16,66,2.1,6)
        d+=1.2*g(3.9,55,2.4,6)-.8*g(0,54,2.7,5)
        # Lips and cupid's bow in the continuous head surface.
        l=40+.5*exp(-((x-6)/4.3)**2)-.38*exp(-(x/4)**2)+.55*(x/21)**3
        t=z-l
        fall=max(0,1-(x/23)**2)
        d+=fall*(4.4*exp(-((t-2.7)/3.7)**2)+4.9*exp(-((t+3)/4)**2)-2.8*exp(-(t/.95)**2))
        d-=1.9*g(21,40,4,3.5)
        color=tones['cf906f']
        color=mix(color,'b35044',.38*g(41,81,21,14)+.32*g(0,69,15,8))
        color=mix(color,'f3b488',.24*g(0,89,6,19)+.2*g(0,16,15,8))
        color=mix(color,'894744',.6*g(29,106,23,11)+.24*g(29,94,19,6)+.25*g(0,61,14,5))
        color=mix(color,'441f1c',g(7.8,63.4,3.7,1.6))
        lip_h=(6.2+1.5*exp(-((x-6)/4)**2) if t>0 else 7.3)*fall**.7
        color=mix(color,'ae534d' if t>0 else 'c86a60',min(1,(lip_h-abs(t)+.9)*.58)*min(1,fall*4))
        color=mix(color,'4c2626',exp(-(t/1.05)**2)*min(1,fall*4))
        if 9<x<54 and 84<z<120:
            top,bot=eye(x)
            v=max(z-top,bot-z,0)
            side=max(0,abs(x-31)-15.4)
            amt=exp(-((v/6)**2+(side/4.5)**2))
            target=globe(x,z)+.85-.24*v
            if bot<z<top: target-=min(3.5,1.5*min(z-bot,top-z))
            d=d*(1-amt)+target*amt
            crease=exp(-((z-top-3.8)/1.15)**2-((x-31)/14)**4)
            d-=crease*.85
            color=mix(color,'4c2626',.55*crease+.57*exp(-(v/1.1)**2-(side/1.5)**2))
        if 67<z<94 and x<58:
            for a,b,w in freckles:
                if abs(a-x)<2 and abs(b-z)<2:
                    color=mix(color,'905a4d',.54*g(a,b,w,w))
        return d,color
    def pt(x,d,z): return (x*.001,-d*.001,1.514+z*.001)
    freckles=[(random.uniform(9,53),random.gauss(80,4),random.uniform(.32,.94)) for _ in range(48)]
    part('Head | continuous facial planes')
    tint=pigments['Head | continuous facial planes']=[]
    rows=[]
    Z=np.r_[np.arange(0,28,2),np.arange(28,123,.63),np.arange(123,210,2),210]
    for z,(width,front,back) in zip(Z,curve(Z)):
        row=[]
        for a in angles(238):
            x=width*sin(a)
            f=(front+back)*.5+(front-back)*.5*copysign(abs(cos(a))**.81,cos(a))
            d,c=face(x,z,f) if cos(a)>.12 else (f,tones['cf906f'])
            tint.append(c)
            row.append(pt(x,d,z))
        rows.append(row)
    rings(rows,complexion)
    part('Head | gaze')
    tint=pigments['Head | gaze']=[]
    for s in [-1,1]:
        grid=[]
        for j in range(32):
            row=[]
            for i in range(85):
                x=15.61+i*30.78/84
                a,b=eye(x)
                z=b+(a-b)*j/31
                r=hypot(x-30.6,z-101.2)
                d=globe(x,z)+.56+.56*exp(-(r/6)**2)
                c=mix(tones['e4d4c6'],'905a4d',.54*abs((x-31)/16)**3)
                if r<6.72:
                    c=mix(tones['5f828f'],'83a9b5',.44+.25*sin(47*atan2(z-101.6,x-30.6))-.09*(z-101))
                    c=mix(c,'182639',(r-5.3)*.98)
                    c=mix(c,'21212a',(3.85-r)*2)
                c=mix(c,'21212a',.54*exp(-(a-z)/2.3))
                tint.append(c)
                row.append(pt(s*x,d,z))
            grid.append(row)
        add([p for row in grid for p in row],[(k,k+1,k+86,k+85)[::s] for j in range(31) for k in range(j*85,j*85+84)],sclera)
    part('Head | lids and brows')
    for s in [-1,1]:
        for dx,dz,r in [(-1.9,2,1.05),(2.3,-1.7,.45)]:
            x,z=30.6+s*dx,101.2+dz
            ball(glint,pt(s*x,globe(x,z)+1.15,z),(.001*r,)*3,n=10)
        for lid in [0,1]:
            path=[]
            radii=[]
            for i in range(35):
                u=i/34
                x=15.6+u*30.8
                z=eye(x)[lid]
                path.append(pt(s*x,globe(x,z)+1,z))
                radii.append(.00018+sin(pi*u)**.5*(.00046 if lid else .00076+.00103*u))
            tube(ear if lid else lashes,path,radii,8)
        for j in range(23):
            u=.18+j*.035
            x=15.6+30.8*u
            z=eye(x)[0]
            d=globe(x,z)+1
            tube(lashes,[pt(s*x,d,z),pt(s*(x+u),d+2,z+.4),pt(s*(x+3*u),d+3,z+1+u*2)],[.00037,.00022,.00003],5,2)
        def surface(x,z):
            w,f,b=curve(z)
            return face(x,z,(f+b)*.5+(f-b)*.5*(1-(x/w)**2)**.405)[0]
        for j in range(13):
            path=[]
            radii=[]
            for i in range(25):
                u=i/24
                x=13+j*.19+2.1*sin(j*36)+u*39
                z=114.9+4.3*sin(1.02*pi*u)-2.4*u**4+(j-6)*.37*(1-u**2)*(.72+.28*sin(pi*u))
                path.append(pt(s*x,surface(x,z)+.34,z))
                radii.append(.0001+.00032*(1-u**5))
            tube(brow,path,radii,6)
        ball(skin,(s*.07,.002,1.596),(.012,.015,.024))
        ball(ear,(s*.077,-.004,1.597),(.004,.006,.013))
        tube(skin,[(s*.074,-.005,1.583),(s*.077,-.008,1.602),(s*.076,-.004,1.61),(s*.076,.007,1.61),(s*.079,.011,1.596),(s*.075,.002,1.581)],.00265,8,4)
        tube(skin,[(s*.078,-.003,1.587),(s*.08,.004,1.599),(s*.076,-.004,1.606)],.0018,7,4)
        ball(brass,(s*.074,-.009,1.577),(.004,)*3)
