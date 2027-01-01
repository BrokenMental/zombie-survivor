using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ZombieSurvivor
{
    internal static partial class ArenaModels
    {
        private static readonly Dictionary<int,Mesh> features=new();
        internal static Mesh CoastFeatures(FaceExpression expression,int blink,int jaw,int gaze)
        {
            if(blink==8) gaze=0;
            int key=(((int)expression*9+blink)*4+gaze)*3+jaw;
            if(!features.TryGetValue(key,out var mesh))
            {
                var builder=new ModelBuilder();
                builder.Expression(expression,blink,jaw,gaze);
                features[key]=mesh=builder.Build("Coastal face "+key);
            }
            return mesh;
        }

        private sealed partial class ModelBuilder
        {
            // One immutable cache per process. The campaign still owns each posed mesh.
            private static readonly Dictionary<string,ModelBuilder> coast = ReadCoast();
            private static Dictionary<string,ModelBuilder> ReadCoast()
            {
                var table=new Dictionary<string,ModelBuilder>();
                using var data=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Coast").bytes));
                int count=data.ReadInt32();
                for(int i=0;i<count;i++)
                {
                    var part=new ModelBuilder();
                    var key=data.ReadString();
                    table.Add(key,part);
                    int pieces=data.ReadInt32();
                    for(int j=0;j<pieces;j++)
                    {
                        var paint=(Paint)data.ReadByte();
                        int n=data.ReadInt32(),faces=data.ReadInt32(),first=part.vertices.Count;
                        for(int k=0;k<n;k++)
                        {
                            Vector3 p=new(data.ReadSingle(),data.ReadSingle(),data.ReadSingle());
                            part.vertices.Add(p);
                            part.uv.Add(key=="face" && paint==Paint.TravelerSkin ? FaceTone(p) :
                                paint==Paint.TravelerHairTaper ? new Vector2(.18f,.12f) :
                                (int)paint>=16 ? PaletteSwatch(paint) :
                                TexturedSwatch(paint,Mathf.Clamp01(.5f+p.x+.31f*p.z),Mathf.Repeat(.34f+p.y,1)));
                        }
                        for(int k=0;k<3*faces;k++) part.triangles.Add(first+data.ReadInt32());
                    }
                }
                return table;
            }

            private static Vector2 FaceTone(Vector3 p)
            {
                float x=Mathf.Abs(p.x), y=p.y;
                float Band(float v,float width)=>Mathf.Exp(-v*v/(width*width));
                float sockets=Band(x-.035f,.022f)*Band(y-.475f,.012f);
                float cheeks=Band(x-.046f,.024f)*Band(y-.451f,.019f);
                float chin=Band(y-.395f,.026f)*Band(x,.058f);
                float shade=.52f+Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.065f,p.z))
                    *(.22f*sockets-.28f*cheeks+.25f*chin);
                return SkinUv(Mathf.Clamp01(.5f+5*p.x),Mathf.Clamp01(shade));
            }

            public void ShapePalm()
            {
                // Preserve the five palm rings shared by the phone and weapon poses.
                for(int i=0;i<VertexCount;i++)
                {
                    Vector3 p=vertices[i];
                    float pad=Mathf.Exp(-Mathf.Pow((p.x+.022f)/.017f,2)-Mathf.Pow(p.y/.032f,2));
                    float edge=Mathf.Exp(-Mathf.Pow((p.x-.026f)/.015f,2)-Mathf.Pow(p.y/.036f,2));
                    float weight=Mathf.InverseLerp(-.006f,.019f,p.z);
                    p.z+=weight*(.006f*pad+.004f*edge-.002f);
                    p.x-=.003f*pad;
                    float knuckle=Mathf.InverseLerp(.014f,.046f,p.y);
                    p.x*=1+.083f*knuckle;
                    p.y+=knuckle*(.003f*Mathf.Cos(303.5f*p.x+Mathf.PI)-.004f*Mathf.InverseLerp(.02f,.04f,p.x));
                    vertices[i]=p;
                }
            }

            public void Expression(FaceExpression expression,int blink,int jaw,int gaze)
            {
                Coast("eye"+blink+gaze);
                int eyebrows=VertexCount;
                Coast("eyes");
                int mouth=VertexCount;
                Coast("mouth");
                float open=expression==FaceExpression.Yawning?Mathf.Lerp(.004f,.016f,blink/7f):jaw*.003f;
                for(int i=0;i<VertexCount;i++)
                {
                    var p=vertices[i];
                    if(i>=mouth)
                    {
                        float weight=Mathf.InverseLerp(.418f,.409f,p.y);
                        float center=1f-Mathf.SmoothStep(0,1,Mathf.Abs(p.x)/.024f);
                        p.y-=weight*open*(.36f+.64f*center);
                        p.x*=1f-open*9f;
                        p.z+=weight*open*.29f;
                    }
                    else if(i>=eyebrows && expression==FaceExpression.Surprised)p.y+=.004f;
                    vertices[i]=p;
                }
                if(open>.002f)
                {
                    float h=.5f*open;
                    Profile(new Vector3(0,.414f-h,.102f),Paint.Ink,1f,20,
                        (-h,.005f,.002f,0),(-h*.63f,.013f,.003f,0),
                        (0,.016f,.004f,0),(h*.72f,.012f,.003f,0),(h,.005f,.002f,0));
                    if(open>.011f)
                        Profile(new Vector3(0,.414f-1.48f*h,.105f),Paint.Rust,1f,16,
                            (-.002f,.004f,.001f,0),(0,.010f,.002f,0),(.0016f,.005f,.001f,0));
                }
            }

            // Articulate the nine existing rings without reordering the phone blend targets.
            public void OffsetDigit(int first,Vector3 offset)
            {
                for(int i=first;i<VertexCount;i++)vertices[i]+=offset;
            }

            public void WrapFinger(int first,Vector3 joint,float length,bool trigger)
            {
                // Cross sections follow a quadratic curve. Y points along the barrel,
                // Z inward across the front of the grip, X down the magazine.
                float depth=trigger?.070f:.056f;
                Vector3 start=new(joint.x,.028f,.005f);
                Vector3 control=new(joint.x,depth+.009f,.006f);
                Vector3 end=new(joint.x,depth,.050f);
                for(int i=first;i<VertexCount;i++)
                {
                    var p=vertices[i]-joint;
                    float t=Mathf.Clamp01(p.y/length+.12f);
                    var a=Vector3.Lerp(start,control,t);
                    var b=Vector3.Lerp(control,end,t);
                    var axis=(b-a).normalized;
                    vertices[i]=Vector3.Lerp(a,b,t)+new Vector3(p.x,-axis.z*p.z,axis.y*p.z);
                }
            }

            public void PhoneEdge(int first,Vector3 wrist,bool thumb)
            {
                for(int i=first;i<VertexCount;i++)
                {
                    Vector3 p=vertices[i]+wrist;
                    // Follow the rounded side rail before coming over the glass.
                    float side=thumb?-1:1;
                    float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.022f,-.006f,p.z));
                    p.x+=side*turn*(thumb?.020f:.014f);
                    if(p.z>-.007f && p.z<.009f)p.x=side*Mathf.Max(.0371f,side*p.x);
                    vertices[i]=p-wrist;
                }
            }

            public void BendDigit(int first,Vector3 origin,float length,float middle,float tip)
            {
                Vector3 a=origin+Vector3.up*(.38f*length)+Vector3.forward*.001f;
                Vector3 b=origin+Vector3.up*(.67f*length)+Vector3.forward*.006f;
                for(int i=first;i<vertices.Count;i++)
                {
                    Vector3 p=vertices[i];
                    float u=(p.y-origin.y)/length;
                    float distal=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.82f,u));
                    float proximal=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.53f,u));
                    p=b+Quaternion.AngleAxis(tip*distal,Vector3.right)*(p-b);
                    vertices[i]=a+Quaternion.AngleAxis(middle*proximal,Vector3.right)*(p-a);
                }
            }

            public void FieldLeg(Vector3 hip,Vector3 knee,Vector3 ankle,bool standing=false)
            {
                if((Worn & Clothing.Trousers)==0)
                {
                    Trousers(hip,knee,ankle,standing:standing);
                    return;
                }
                int first=VertexCount;
                int index=triangles.Count;
                Coast("trousers");
                var upper=Quaternion.FromToRotation(Vector3.down,knee-hip);
                var lower=Quaternion.FromToRotation(Vector3.down,ankle-knee);
                float side=Mathf.Sign(hip.x);
                for(int i=first;i<VertexCount;i++)
                {
                    var p=vertices[i];
                    var axis=p.y<=1?Vector3.LerpUnclamped(hip,knee,p.y):Vector3.LerpUnclamped(knee,ankle,p.y-1);
                    var rot=Quaternion.Slerp(upper,lower,Mathf.InverseLerp(.74f,1.24f,p.y));
                    vertices[i]=axis+rot*new Vector3(side*p.x,0,p.z);
                    uv[i]=TexturedSwatch(Paint.Denim,Mathf.Clamp01(.5f+p.x*4),Mathf.Clamp01(p.y*.5f));
                }
                if(side<0)
                    for(int i=index;i<triangles.Count;i+=3)
                        (triangles[i],triangles[i+1])=(triangles[i+1],triangles[i]);
            }

            public void FieldShoe(Vector3 center,Quaternion rotation)
            {
                int first=VertexCount;
                Coast("shoe");
                for(int i=first;i<VertexCount;i++) vertices[i]=center+rotation*vertices[i];
            }

            public void Coast(string key)
            {
                int start=VertexCount;
                AppendUndeadHead(coast[key],Vector3.zero);
                if(key!="face")return;
                // Feather the light across the malar plane without flattening the nose or lips.
                var shape=coast[key];
                var sums=new Vector3[shape.VertexCount];
                for(int t=0;t<shape.triangles.Count;t+=3)
                {
                    int a=shape.triangles[t],b=shape.triangles[t+1],c=shape.triangles[t+2];
                    var n=Vector3.Cross(shape.vertices[b]-shape.vertices[a],shape.vertices[c]-shape.vertices[a]);
                    sums[a]+=n;sums[b]+=n;sums[c]+=n;
                }
                for(int i=0;i<sums.Length;i++)
                {
                    var p=shape.vertices[i];
                    if(p.z<.046f || sums[i].sqrMagnitude<1e-13f)continue;
                    float x=Mathf.Abs(p.x);
                    float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.012f,.029f,x))
                        *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.073f,.052f,x))
                        *Mathf.Exp(-Mathf.Pow((p.y-.458f)/.036f,2));
                    if(w<.01f)continue;
                    var plane=new Vector3(p.x*7,(p.y-.454f)*3,1).normalized;
                    smoothNormals.Add((start+i,Vector3.Slerp((sums[i]*10000).normalized,plane,.51f*w)));
                }
            }

            private Vector3[] coatRest;
            private static readonly Dictionary<EnemySettings.EnemyKind,ModelBuilder> coats=new();
            public void Coat(EnemySettings.EnemyKind kind,Paint color,float shoulder,Vector3 pivot,Quaternion rotation)
            {
                if(!coats.TryGetValue(kind,out var pattern))
                {
                    pattern=new ModelBuilder{Undead=true};
                    int id=(int)kind;
                    float width=shoulder+.014f;
                    float depth=.115f+shoulder*.221f;
                    float hem=-.312f-.037f*(id%4);
                    var plate=kind==EnemySettings.EnemyKind.Armored;
                    pattern.Profile(Vector3.zero,plate?Paint.ArmorPlate:color,.84f,20,
                        (hem,width*.87f,depth*.93f,0),(hem+.038f,width*.89f,depth,0),
                        (-.217f,width*.78f,depth*.89f,0),(-.148f,width*.77f,depth*.91f,0),
                        (-.094f,width*.85f,depth,0),(.066f,width,depth*1.11f,.012f),
                        (.158f,width*1.05f,depth*1.09f,.005f),(.21f,width*.94f,depth*.93f,0),
                        (.24f,width*.58f,depth*.71f,0),(.29f,.082f,.089f,0));
                    for(int i=0;i<pattern.vertices.Count;i++)
                    {
                        var p=pattern.vertices[i];
                        float seam=Mathf.Atan2(p.x,p.z);
                        float fold=Mathf.Sin(9*seam+4*p.y+id)*.009f;
                        p.z+=fold*Mathf.InverseLerp(.2f,-.14f,p.y);
                        p.y-=Mathf.InverseLerp(hem+.1f,hem,p.y)*(.015f+.03f*Mathf.Sin(6*seam+id));
                        pattern.vertices[i]=p;
                    }
                    if(plate)
                    {
                        for(int rib=0;rib<3;rib++)
                            pattern.SoftBox(0,-.122f+.085f*rib,depth+.025f,width*1.54f,.080f,.049f,Paint.ArmorPlate,.014f);
                    }
                    pattern.Profile(Vector3.zero,plate?Paint.Steel:Paint.Boots,1,16,
                        (.223f,.112f,.113f,0),(.254f,.109f,.11f,0),(.283f,.10f,.10f,0));
                    if(plate)
                        pattern.SoftBox(0,.034f,depth,.395f,.292f,.103f,Paint.ArmorPlate,.055f,.041f);
                    else
                        pattern.Cord(.009f,Paint.Boots,new Vector3(.02f,.254f,.105f),
                            new Vector3(.007f,.142f,depth*1.12f),new Vector3(.014f,.065f,.015f+depth*1.11f),
                            new Vector3(.007f,-.11f,depth),new Vector3(-.014f,-.204f,.91f*depth),
                            new Vector3(-.032f,hem,depth*.94f));
                    pattern.coatRest=pattern.vertices.ToArray();
                    coats.Add(kind,pattern);
                }
                coatRest=pattern.coatRest;
                int start=VertexCount;
                AppendUndeadHead(pattern,Vector3.zero);
                for(int i=0;i<coatRest.Length;i++)
                {
                    var p=FitUndeadTorso(coatRest[i]);
                    float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.19f,.025f,p.y));
                    vertices[start+i]=Vector3.Lerp(p,pivot+rotation*(p-pivot),weight);
                }
            }

            public void Infected(Vector3 origin,Paint skin,int variant,float jaw,UndeadMood mood)
            {
                var src=coast["infected"];
                int first=VertexCount;
                float width=.93f+.041f*(variant%4);
                float gap=mood==UndeadMood.Flinch?.006f:.012f+.033f*jaw;
                float sign=(variant&1)==0?1:-1;
                for(int i=0;i<src.vertices.Count;i++)
                {
                    var p=src.vertices[i];
                    float chin=Mathf.InverseLerp(.473f,.410f,p.y);
                    p.y-=gap*chin;
                    p.x=p.x*width+sign*chin*.009f;
                    float brow=Mathf.InverseLerp(.565f,.613f,p.y);
                    p.y+=brow*(variant%3-1)*.011f;
                    p.z+=brow*(variant%2)*.009f;
                    var tag=src.uv[i];
                    if((int)(tag.x*16)==3) tag=PaletteSwatch(skin);
                    vertices.Add(origin+p);
                    uv.Add(tag);
                }
                foreach(var index in src.triangles) triangles.Add(first+index);
                Profile(origin,skin,1,16,(.238f,.063f,.059f,-.026f),(.36f,.052f,.055f,-.026f),
                    (.49f,.071f,.067f,-.018f));
                var kind=(EnemySettings.EnemyKind)variant;
                if(kind is EnemySettings.EnemyKind.Armored or EnemySettings.EnemyKind.Ambusher or EnemySettings.EnemyKind.Charger)
                {
                    bool mask=kind==EnemySettings.EnemyKind.Ambusher;
                    Paint casing=mask?Paint.Ink:kind==EnemySettings.EnemyKind.Charger?Paint.Amber:Paint.ArmorPlate;
                    Profile(origin,casing,.91f,30,(.587f,.123f,.144f,0),(.60f,.137f,.155f,0),
                        (.637f,.127f,.139f,-.007f),(.676f,.098f,.115f,-.009f),(.703f,.018f,.032f,-.009f));
                    if(mask)
                    {
                        Profile(origin,Paint.Navy,.84f,20,(.359f,.074f,.077f,.026f),
                            (.433f,.098f,.106f,.036f),(.507f,.104f,.10f,.046f));
                        return;
                    }
                }
                int begin=VertexCount;
                var mouth=origin+new Vector3(sign*.004f,.454f-gap*.6f,.115f);
                SoftBox(mouth.x,mouth.y,mouth.z,.073f*width,gap+.014f,.018f,Paint.Rust,.007f);
                SoftBox(mouth.x,mouth.y,mouth.z+.006f,.066f*width,gap,.012f,Paint.Ink,.005f);
                for(int t=-2;t<=2;t++)
                    if(t!=sign) Box(mouth.x+t*.011f,mouth.y+gap*.5f-.003f,mouth.z+.013f,.009f,.007f,.004f,Paint.Bandage,.001f);
                RotateFrom(begin,mouth,Quaternion.Euler(0,0,sign*7));
            }

            // Recessed joints and a contrasting plinth stay inside one continuous wall collider.
            public void Masonry(Vector3 c,Vector3 size,Paint paint,int district)
            {
                bool alongX=size.x>size.z;
                float span=alongX?size.x:size.z;
                float depth=alongX?size.z:size.x;
                if(size.y<1.2f || depth>.48f || span<.54f || depth<.09f)
                {
                    Box(c.x,c.y,c.z,size.x,size.y,size.z,paint,.006f);
                    return;
                }
                float bottom=c.y-size.y*.5f;
                float plinth=Mathf.Min(.38f,size.y*.14f);
                void Course(float offset,float length,float y,float h,float d,Paint color)
                {
                    Box(c.x+(alongX?offset:0),bottom+y,c.z+(alongX?0:offset),
                        alongX?length:d,h,alongX?d:length,color,.004f);
                }
                Course(0,span,plinth*.5f,plinth,depth,district%3==0?Paint.Rust:Paint.Navy);
                float height=size.y-plinth;
                Course(0,span,plinth+height*.5f,height,depth-.026f,Paint.Boots);
                int bays=Mathf.Clamp(Mathf.RoundToInt(span/(district%3==0?1.45f:2.15f)),1,8);
                float pitch=span/bays;
                for(int i=0;i<bays;i++)
                    Course((i+.5f)*pitch-span*.5f,pitch-.009f,plinth+height*.5f,height-.012f,depth,paint);
            }

            public void ClosetFront(bool sliding)
            {
                float center=sliding?1.035f:.410f;
                float width=sliding?.72f:.85f;
                SoftBox(.006f,1.04f,center,.055f,2,width,Paint.Boots,.009f);
                for(int i=0;i<9;i++)
                    SoftBox(-.033f,1.04f,center+(i-4)*width/9,.025f,1.987f,width/9-.004f,Paint.Rust,.004f);
                // Recessed rails frame the slats without widening the collision footprint.
                foreach(float y in new[]{.066f,2.014f})
                    SoftBox(-.041f,y,center,.018f,.045f,width-.012f,Paint.Boots,.006f);
                if(!sliding) return;
                // Local X scale is 0.68. The grip lands at (-.51,1.09,.54) relative to the closet.
                foreach(float y in new[]{.938f,1.242f})
                    Pipe(new Vector3(-.044f,y,1.23f),new Vector3(-.1103f,y,1.23f),.012f,Paint.Steel);
                Pipe(new Vector3(-.1103f,.921f,1.23f),new Vector3(-.1103f,1.259f,1.23f),.016f,Paint.Amber);
            }
        }
    }
}
