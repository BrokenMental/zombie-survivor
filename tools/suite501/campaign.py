"""Materialise the optional art trial only in a fresh copy of the campaign."""
from pathlib import Path
import sys
root=Path(sys.argv[1]).resolve()
base=Path(__file__).resolve().parents[2]
assert root.parent.parent==base/'.utmp' and root.parent.name.startswith('run-')
assert (root/'review-project').read_text().strip()=='Coast'
scripts=root/'Assets/_Game/Scripts'
assert (root/'Assets/_Game/Resources/Coast.bytes').stat().st_size>1024
def load(name):return (scripts/name).read_text(encoding='utf-8-sig')
def save(name,text): (scripts/name).write_text(text,encoding='utf8')
def replace(text,start,end,body):
    a=text.index(start)
    return text[:a]+body+text[text.index(end,a):]
models='ArenaModels.cs'
s=load(models)
s=s.replace('private sealed class ModelBuilder','private sealed partial class ModelBuilder')
save('Coast.cs',Path(__file__).with_name('Coast.cs').read_text(encoding='utf-8-sig'))
s=replace(s,'            else\n                model.Profile(Vector3.zero, Paint.Jacket, TravelerJacketRoundness','            int seatStart', '''            else model.Coast("shirt");
            int torsoEnd=model.VertexCount;
            if(model.BareChest)
            {
                model.FitJacket(0,torsoEnd);
                model.BlendShoulders(torsoEnd);
            }
            model.Coast("neck");
''')
s=replace(s,'            if (!model.BareChest)\n            {\n                model.JacketDetail','        private static Mesh CreateSurvivor(','''            model.FitJacket(seatStart,model.VertexCount);
            if ((model.Worn & Clothing.Trousers)==0) model.BlendShorts(seatStart,seatEnd);
            if (wearPack) model.Coast("pack");
            model.Coast("face");
            if ((model.Worn & Clothing.Cap) != 0)
                AddCap(model, new Vector3(0f, .516f, -.006f));
            else model.Coast("hair");
        }

''')
s=replace(s,'            model.SoftBox(0f, .32f, 0f, 2.08f','            return model.Build("House bed");','''            model.Coast("bed");
            for(int i=-2;i<=2;i++)
                model.SoftBox(i*.418f,.695f,1.56f,.413f,1.37f,.19f,Paint.DeepGreen,.057f,.046f);
''')

s=s.replace('mesh.SetVertices(vertices);','if(vertices.Count>65534) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;\n                mesh.SetVertices(vertices);')
s=s.replace('model.Trousers(hip, knee, ankle);','model.FieldLeg(hip, knee, ankle);')
s=s.replace('if (traveler) model.Trousers(hip, knee, ankle, standing: true);','if (traveler) model.FieldLeg(hip, knee, ankle, standing: true);')
s=replace(s,'                model.TravelerPart("Hiker", center, rotation);','            var ankle = center + (rotation', '''                model.FieldShoe(center,rotation??Quaternion.identity);
                return;
            }
''')
s=s.replace('var points = outfits[(int)kind].Points;', 'var points = coatRest;')
s=s.replace('Mesh TravelerHand(bool grasp = false)','Mesh TravelerHand(bool grasp = false,float amount = 0f)')
s=replace(s,'                  .0096f - finger','            }\n            Vector3 thumb = new(-.027f', '''                  .0096f - finger * .00047f, .0097f, .012f);
                float t=grasp?1:Mathf.SmoothStep(0,1,Mathf.Clamp01(amount*1.18f-(3-finger)*.058f));
                float baseAngle=Mathf.Lerp(12+finger*3,finger==0?32:45+finger*5,t);
                model.BendDigit(first,joint,length,Mathf.Lerp(6+finger*2,finger==0?29:54+finger*3,t),
                    Mathf.Lerp(2,finger==0?14:26,t));
                model.RotateFrom(first,joint,Quaternion.Euler(baseAngle,0,-spread*Mathf.Lerp(2.3f,1.2f,t)));
''')
s=replace(s,'            TravelerDigit(model, thumb + Vector3.up','            return model.Build(grasp ?', '''            float opposition=grasp?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,1f,amount));
            TravelerDigit(model,thumb+Vector3.up*.018f,.062f,.0125f,.0135f,.012f);
            model.BendDigit(thumbStart,thumb,.062f,opposition*16,opposition*12);
            model.RotateFrom(thumbStart,thumb,Quaternion.Slerp(Quaternion.Euler(21,9,41),
                Quaternion.Euler(45,22,-21),opposition));
''')
save(models,s)
hotel='ArenaModels.Hotel.cs'
s=load(hotel)
s=replace(s,'            float z = sliding ? 1.035f','            return model.Build(sliding ? "501 wardrobe', '            model.ClosetFront(sliding);\n')
s=replace(s,'            model.SoftBox(0f, .472f','            return model.Build("House chair");','            model.Coast("chair");\n')
s=s.replace('model.Box(center.x, center.y, center.z, size.x, size.y, size.z, paint);','model.Masonry(center,size,paint,0);')
s=replace(s,'                    // Bed frame, headboard','                    // Nightstand', '''                    var frame=new Vector3(bedX,.24f,bedZ);
                    cover.Add(new Bounds(frame,new Vector3(1.62f,.48f,2.32f)));
                    cover.Add(new Bounds(new Vector3(bedX,.62f,bedZ+side*1.12f),new Vector3(1.66f,.86f,.16f)));
                    model.SoftBox(bedX,.255f,bedZ,1.61f,.45f,2.31f,Paint.DeepGreen,.064f,.044f);
                    model.SoftBox(bedX,.538f,bedZ,1.55f,.15f,2.21f,Paint.Ivory,.07f,.036f);
                    for(int n=-2;n<=2;n++)
                        model.SoftBox(bedX+n*.33f,.62f,bedZ+side*1.12f,.324f,.86f,.16f,Paint.DeepGreen,.033f,.034f);
                    for(int n=-1;n<=1;n+=2)
                        model.SoftBox(bedX+n*.37f,.668f,bedZ+side*.74f,.71f,.142f,.434f,Paint.Bandage,.104f,.063f);
                    model.SoftBox(bedX,.625f,bedZ-side*.653f,1.59f,.089f,.61f,Paint.Denim,.044f,.038f);

''')
s=replace(s,'                    model.SoftBox(0f, 2.85f, z + side','                    model.Box(0f, 2.55f, z + side',"""                    float eave=z+side*1.06f;
                    model.SoftBox(0,2.895f,eave,5.25f,.17f,2.45f,Paint.DeepGreen,.08f,.037f);
                    for(int i=-12;i<=12;i++)
                        model.Box(i*.206f,2.768f,eave,.179f,.087f,2.24f,Paint.Rust,.012f);
                    model.SoftBox(0,2.79f,z+side*2.22f,5.21f,.54f,.18f,Paint.Navy,.071f,.025f);
""")
s=replace(s,'                model.SoftBox(-5.65f, .53f','                model.HotelSign("RECEPTION"', """                model.SoftBox(-5.65f,.53f,-2.35f,4.43f,1.06f,.76f,Paint.DeepGreen,.145f,.03f);
                cover.Add(new Bounds(new Vector3(-5.65f,.53f,-2.35f),new Vector3(4.45f,1.06f,.88f)));
                for(int i=-18;i<=18;i++)
                    model.Box(-5.65f+i*.11f,.55f,-1.94f,.085f,.96f,.062f,Paint.Rust,.009f);
                model.SoftBox(-5.65f,1.10f,-2.35f,4.60f,.12f,1.02f,Paint.Ivory,.166f,.024f);
                model.Box(-5.13f,.76f,-1.899f,1.96f,.38f,.021f,Paint.Bandage,.006f);
""")
save(hotel,s)
env='ArenaModels.Environment.cs'
s=replace(load(env),'            for (int slat = 0; slat < 4; slat++)','            return model.Build("Park bench");',"""            // Steam-bent teak with a continuous steel support at each end.
            for(int i=0;i<11;i++)
            {
                float t=i/10f;
                float a=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,.72f,t));
                float y=.455f-.03f*Mathf.Sin(t*5f)+Mathf.Max(0,t-.6f)*.84f;
                float z=.222f-.8f*Mathf.Min(t,.55f)-.15f*Mathf.Max(0,t-.55f);
                model.Box(0,y,z,1.85f,.048f,.071f,i%3==0?Paint.OchreSkin:Paint.Rust,.009f,
                    new Vector3(a*78f,0,0));
            }
            foreach(float x in new[]{-.672f,.672f})
            {
                model.Cord(.034f,Paint.Steel,new Vector3(x,.03f,.18f),new Vector3(x,.38f,.134f),
                    new Vector3(x,.385f,-.19f),new Vector3(x,.791f,-.327f));
                model.Pipe(new Vector3(x,.03f,-.188f),new Vector3(x,.381f,-.135f),.031f,Paint.Steel);
            }
""")
s=s.replace('Paint canopy = block % 3 == 1 ? Paint.Jacket : Paint.Cyan;', 'Paint canopy = block % 3 == 1 ? Paint.DeepGreen : Paint.Navy;')
s=replace(s,'            model.RoundedBox(0, 1.28f, 0, .19f','            return model.Build("Street lamp");',"""            model.Profile(Vector3.zero,Paint.Navy,1,16,(0,.145f,.145f,0),(.08f,.146f,.146f,0),
                (.11f,.118f,.118f,0),(.37f,.098f,.098f,0),(.44f,.067f,.067f,0),
                (2.19f,.041f,.041f,0),(2.365f,.045f,.045f,.036f),(2.47f,.043f,.043f,.125f),
                (2.532f,.04f,.04f,.246f),(2.54f,.025f,.025f,.333f));
            model.Profile(Vector3.zero,Paint.Ivory,.78f,16,(2.486f,.074f,.13f,.286f),
                (2.52f,.128f,.215f,.286f),(2.602f,.148f,.23f,.286f));
            model.Profile(Vector3.zero,Paint.Steel,.78f,16,(2.6f,.173f,.267f,.286f),
                (2.642f,.171f,.261f,.286f),(2.712f,.089f,.145f,.286f),(2.74f,.042f,.071f,.286f));
""")
save(env,s.replace('model.Box(center.x, center.y, center.z, extent.x, extent.y, extent.z, paint, .045f);','model.Masonry(center,extent,paint,block);'))
z='ArenaModels.Zombies.cs'
save(z,load(z).replace('model.UndeadOutfit(kind, hip, strike * chest);',
    'model.Coat(kind,clothing,shoulder,hip,strike*chest);').replace('            int slot = (int)kind;\n            var head = undeadHeadGeometry','''            if(VisualTrial.Person)
            {
                model.Infected(origin,skin,(int)kind,jaw,mood);
                return;
            }
            int slot = (int)kind;
            var head = undeadHeadGeometry'''))
player='PlayerController.cs'
s=load(player).replace('faceMaterial = faceRenderer.sharedMaterial;', '''faceMaterial = faceRenderer.sharedMaterial;
                    faceMaterial.CopyPropertiesFromMaterial(body.sharedMaterial);''')
s=replace(s,'            if (VisualTrial.Anatomy && faceFilter)','        internal void SetCinematicArmMode','''            float phase=Mathf.Repeat(Time.time+1.2f,3.73f);
            int blink=expression==ArenaModels.FaceExpression.Sleeping?8:
                expression!=ArenaModels.FaceExpression.Normal || phase>=.195f?0:
                Mathf.RoundToInt(8*Mathf.SmoothStep(0,1,Mathf.Min(phase/.067f,(.195f-phase)/.106f)));
            int direction=IsWakingUp?Mathf.Clamp(wakeRig.Gaze,0,3):
                phonePoseMode!=PhonePoseMode.None && !HasAnsweredPhone?3:0;
            var shell=ArenaModels.CoastFeatures(expression,blink,jaw,direction);
            if(faceFilter.sharedMesh!=shell) faceFilter.sharedMesh=shell;
        }

''')
save(player,s)
arms='TravelerArms.cs'
s=load(arms).replace('.044f, .046f, .041f, .041f, .042f, .036f, .030f','.045f, .043f, .041f, .039f, .036f, .033f, .030f')
s=s.replace('private readonly Vector3[] graspVertices;', '''private static readonly Vector3[][] gripSteps=new Vector3[9][];
        private static readonly Vector3[][] normalSteps=new Vector3[9][];
        private readonly Vector3[] graspVertices;''')
s=replace(s,'                var grasp = ArenaModels.TravelerHand','                var grip = ArenaModels.TravelerPhoneGrip', '''                if(gripSteps[0]==null)
                {
                    for(int k=0;k<=8;k++)
                    {
                        var pose=ArenaModels.TravelerHand(amount:k/8f);
                        Debug.Assert(pose.vertexCount==handVertices.Length);
                        gripSteps[k]=pose.vertices;
                        normalSteps[k]=pose.normals;
                        UnityEngine.Object.Destroy(pose);
                    }
                }
                graspVertices=gripSteps[8];
                graspNormals=normalSteps[8];
''')
s=s.replace('Vector3 handMirror = new(side, 1f, 1f);','''Vector3 handMirror = new(side, 1f, 1f);
            float phase=Mathf.Clamp01(grasp)*8;
            int gripFrame=Mathf.Min(7,(int)phase);
            float blend=phase-gripFrame;''')
s=s.replace('Vector3.Lerp(point, graspVertices[i], grasp)','Vector3.Lerp(gripSteps[gripFrame][i],gripSteps[gripFrame+1][i],blend)')
s=s.replace('Vector3.Lerp(normal, graspNormals[i], grasp)','Vector3.Lerp(normalSteps[gripFrame][i],normalSteps[gripFrame+1][i],blend)')
save(arms,s)
for name,checks in {
    models:['partial class ModelBuilder','FieldShoe(center','model.FieldLeg(hip','var points = coatRest;'],
    env:['model.Masonry(center,extent','Steam-bent teak'],
    hotel:['model.ClosetFront(sliding)','model.Masonry(center,size'],
    z:['model.Coat(kind','model.Infected(origin'],
    player:['ArenaModels.CoastFeatures','CopyPropertiesFromMaterial'],
    arms:['.045f, .043f, .041f, .039f']
}.items():
    for check in checks:
        if check not in load(name): raise ValueError(f'Campaign source changed: {name} {check}')
print('Coast campaign staged')
if (root/'survey').exists() or (root/'survey-manual').exists():
    save('Survey.cs',Path(__file__).with_name('Survey.cs').read_text(encoding='utf-8-sig'))
elif (scripts/'Survey.cs').exists():
    save('Survey.cs','// No test runner in the interactive build.\n')
