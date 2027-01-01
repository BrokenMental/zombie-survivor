"""Bake the visible bands of the eye at each lid position in the face frame."""
# The iris never changes size. Clip it against the same aperture as the sclera.
def eye_frame(step,gaze):
    key=f'eye{step}{gaze}'
    def patch(paint,m,n,sample):
        pts=[head(*sample(i/(m-1),j/(n-1))) for j in range(n) for i in range(m)]
        faces=[]
        for j in range(n-1):
            for i in range(m-1):
                a=j*m+i
                faces.extend(((a,a+1,a+m),(a+1,a+m+1,a+m)))
        parts[key].append((paint,pts,faces))
    blink=step/8
    for sign in (-1,1):
        def shell(x,v,bias=0):
            t=(abs(x)-.032)/.0154
            low,high=eyelid(t,False)[2],eyelid(t,True)[2]
            z=low+(high-low)*v
            y=face_y(x,z)-.0021-.0045*(1-t*t)*sin(pi*v)
            return x,y-bias,z
        bottom=.31*blink
        top=1-.69*blink
        def band(color,a,b,bias,rows):
            patch(color,27,rows,lambda u,v:shell(sign*.032+(2*u-1)*.0154,a+(b-a)*v,bias))
        if step<8:
            band(5,bottom,top,0,11)
            cx=.032*sign+(0,-.004,.004,0)[gaze]
            cz=1.6315-(.0021 if gaze==3 else 0)
            for radius,paint,bias in ((.0052,0,.00034),(.00265,6,.0006),(.00067,5,.00092)):
                def disk(u,v):
                    x=cx+radius*(2*u-1)+(-.0012 if paint==5 else 0)
                    h=radius*sqrt(max(0,1-(2*u-1)**2))
                    z=cz+(2*v-1)*h+(.001 if paint==5 else 0)
                    t=(abs(x)-.032)/.0154
                    lo=eyelid(t,False)[2]
                    hi=eyelid(t,True)[2]
                    return shell(x,max(bottom,min(top,(z-lo)/(hi-lo))),bias)
                patch(paint,17,9,disk)
        if step:
            band(16,0,bottom,.00062,5)
            band(16,top,1,.00062,9)
        band(6,top-.095,top+.09,.00165,3)
    assert (step==8)==all(color in (16,6) for color,_,_ in parts[key])
for step in range(9):
    for gaze in range(4 if step<8 else 1):
        eye_frame(step,gaze)
