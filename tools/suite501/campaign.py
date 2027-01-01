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
s=s.replace('Mesh TravelerHand(bool grasp = false)','Mesh TravelerHand(bool grasp = false,float amount = 0f,int tool = 0)')
s=s.replace("            for (int finger = 0; finger < 4; finger++)", "            model.ShapePalm();\n            for (int finger = 0; finger < 4; finger++)",1)
assert s.index('model.ShapePalm()')>s.index('Mesh TravelerHand(')
s=replace(s,'                  .0096f - finger','            }\n            Vector3 thumb = new(-.027f', '''                  .0096f - finger * .00047f, .0097f, .012f);
                if(tool!=0)
                {
                    model.WrapFinger(first,joint,length,tool==1 && finger==0);
                    continue;
                }
                float t=grasp?1:Mathf.SmoothStep(0,1,Mathf.Clamp01(amount*1.18f-(3-finger)*.058f));
                float baseAngle=Mathf.Lerp(12+finger*3,finger==0?32:45+finger*5,t);
                model.BendDigit(first,joint,length,Mathf.Lerp(6+finger*2,finger==0?29:54+finger*3,t),
                    Mathf.Lerp(2,finger==0?14:26,t));
                model.RotateFrom(first,joint,Quaternion.Euler(baseAngle,0,-spread*Mathf.Lerp(2.3f,1.2f,t)));
''')
s=replace(s,'            TravelerDigit(model, thumb + Vector3.up','            return model.Build(grasp ?', '''            float opposition=grasp?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,1f,amount));
            TravelerDigit(model,thumb+Vector3.up*.018f,.062f,.0125f,.0135f,.012f);
            if(tool!=0)
            {
                var baseJoint=tool==3?new Vector3(-.027f,-.004f,.005f):new Vector3(-.023f,-.020f,.002f);
                model.RotateFrom(thumbStart,thumb,Quaternion.Euler(tool==3?63:143,0,0));
                model.OffsetDigit(thumbStart,baseJoint-thumb);
            }
            else
            {
                model.BendDigit(thumbStart,thumb,.062f,opposition*16,opposition*12);
                model.RotateFrom(thumbStart,thumb,Quaternion.Slerp(Quaternion.Euler(21,9,41),
                    Quaternion.Euler(45,22,-21),opposition));
            }
''')
s=s.replace('float height = ridge + r * r * (1 - r) * (fold + .72f * Mathf.Cos(2 * a - seed));',
    'float height = ridge + r*r*(1-r)*(.63f*fold + .47f*Mathf.Cos(2*a-seed) + .13f*Mathf.Sin(7*a+seed+4*r));')
save(models,s)
vision='PlayerVision.cs'
save(vision,load(vision).replace('new Color(.56f, .60f, .67f)','new Color(.56f, .585f, .625f)')
    .replace('ambientGroundColor = Color.Lerp(ambient,','ambientGroundColor = Color.Lerp(ambient * new Color(.91f,.86f,.82f),'))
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
s=load(models)
s=s.replace('new Vector3(.6f, .15f, .8f)));','new Vector3(.6f, .15f, .8f)));\n                model.PhoneEdge(first,wrist,false);')
s=s.replace('return model.Build("Traveler phone grip");','model.PhoneEdge(thumbStart,wrist,true);\n            return model.Build("Traveler phone grip");')
save(models,s)
rig='TravelerRig.cs'
s=replace(load(rig),'                        float edge = (foot.Pitch','                    }\n                    else', """                        // The sole spans +/-145 mm scaled by .88, 65 mm ahead of the ankle.
                        float edge=.145f*.88f+(foot.Pitch>0f?.065f:-.065f);
                        clearance=edge*Mathf.Sin(angle)+.100f*(Mathf.Cos(angle)-1f);
""")
s=s.replace('float shoulderRecoil = 0f)\n        {\n            posingPhone = false;',"""float shoulderRecoil = 0f, EncounterSession ground = null)
        {
            posingPhone = false;""",1)
# Keep the slope out of the next frame's ankle pitch limiter.
s=s.replace('internal float Yaw, Pitch,','internal float Yaw, Grade, Pitch,')
s=s.replace('float previousPitch = foot.Pitch;', 'float previousPitch = foot.Pitch+foot.Grade;\n                    foot.Pitch=previousPitch;\n                    foot.Grade=0;')
s=s.replace('foot.Pitch = 0f;', 'foot.Grade = foot.Pitch = 0f;')
s=s.replace('foot.StopStartPitch = foot.Pitch;', 'foot.Grade=0; foot.StopStartPitch = foot.Pitch;')
s=s.replace('if (shift.sqrMagnitude > limit * limit)','if (stairs == null && shift.sqrMagnitude > limit * limit)')
s=s.replace('float toe = Mathf.Cos(yaw * Mathf.Deg2Rad) * .05f;', 'float toe = Mathf.Cos(yaw * Mathf.Deg2Rad) * .065f;')
s=s.replace('stance = .46f;', 'stance = .51f;')
s=s.replace('            foot.Position.y += .21f * clearance;', '''            float riseTime=Mathf.Clamp01(Mathf.Abs(next.y-plant.y)/.37f);
            foot.Position.y += (.21f+.09f*riseTime)*clearance;''')
s=s.replace('                    if (stairs != null) continue;',"""                    if(stairs!=null)
                    {
                        float facingZ=Mathf.Cos(foot.Yaw*Mathf.Deg2Rad);
                        float toe=foot.Position.z+facingZ*.065f;
                        if(!foot.Swinging)foot.Position.y=stairs.FloorY(toe,false)+.100f;
                        else
                        {
                            float r=foot.Pitch*Mathf.Deg2Rad;
                            float c=Mathf.Cos(r),s=Mathf.Sin(r);
                            float Required(float z)=>stairs.FloorY(foot.Position.z+facingZ*(z*c-.1f*s),false)+.10f*c+z*s;
                            // Sample across a nosing, where the two ends can be on different steps.
                            float minimum=Required(-.0626f);
                            for(int k=1;k<=12;k++)
                                minimum=Mathf.Max(minimum,Required(-.0626f+k*(.2552f/12)));
                            foot.Position.y=Mathf.Max(foot.Position.y,minimum+.002f);
                        }
                        continue;
                    }""",1)
s=s.replace('                    // Match clearance to the active footwear geometry',"""                    if(ground!=null && poses.WearingShoes && Mathf.Abs(root.y-ground.StreetHeight(root)-1)<.065f)
                    {
                        var along=Quaternion.Euler(0,foot.Yaw,0)*Vector3.forward;
                        float heel=ground.StreetHeight(foot.Position-along*.0626f);
                        float toe=ground.StreetHeight(foot.Position+along*.1926f);
                        float grade=Mathf.Atan2(toe-heel,.2552f);
                        if(Mathf.Abs(grade)>.001f && Mathf.Abs(grade)<.46f)
                        {
                            float pitch=foot.Pitch*Mathf.Deg2Rad;
                            float relative=pitch-grade;
                            float contactEdge=pitch>0?.1926f:-.0626f;
                            float baseY=heel+.0626f*Mathf.Tan(grade)+root.y-ground.StreetHeight(root)-1;
                            float height=(contactEdge*Mathf.Sin(pitch)+.100f*Mathf.Cos(pitch))/Mathf.Cos(grade);
                            foot.Grade=grade*Mathf.Rad2Deg;
                            foot.Pitch=relative*Mathf.Rad2Deg;
                            foot.Position.y=baseY+height+swingLift*liftCurve*gaitBlend;
                            continue;
                        }
                    }
                    // Match clearance to the active footwear geometry""")
s=s.replace('Mathf.Min(.09f, drop)','Mathf.Min(stairStride?.30f:.09f, drop)')
s=s.replace('        private void AnimateTorso(', '        private bool stairStride;\n        private void AnimateTorso(')
s=s.replace('            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);\n            float distance', '            stairStride=stairs!=null;\n            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);\n            float distance')
s=s.replace('            else if (wasWalking || stopTime > 0f)',"""            else if(stairs!=null)
            {
                // Settle on tread centres instead of falling back to a flat bind pose.
                wasWalking=false;
                stopTime=0;
                ResetTurn(yaw);
                gaitBlend=Mathf.MoveTowards(gaitBlend,0,dt*6);
                runBlend=Mathf.MoveTowards(runBlend,0,dt*6);
                hipDrop=Mathf.MoveTowards(hipDrop,.035f,dt);
                foreach(var foot in feet)
                {
                    var ankle=root+heading*(RestAnkle+foot.RestOffset);
                    float toe=.065f*Mathf.Cos(yaw*Mathf.Deg2Rad);
                    ankle.z=stairs.TreadCenter(ankle.z+toe)-toe;
                    ankle.y=stairs.FloorY(ankle.z+toe,false)+.10f;
                    foot.Position=ankle;
                    foot.Yaw=yaw;
                    foot.Grade=foot.Pitch=0;
                    foot.Swinging=false;
                }
                Mesh.name="Traveler (stair hold)";
            }
            else if (wasWalking || stopTime > 0f)""",1)
save(rig,s)
weapons='ArenaModels.Weapons.cs'
s=load(weapons)
receiver='                AddReceiverDetail(model, .059f, .092f, .110f);'
assert receiver in s
save(weapons,s.replace(receiver,"""                model.Cord(.009f,Paint.Steel,new Vector3(0,-.021f,.110f),
                    new Vector3(0,-.047f,.098f),new Vector3(0,-.068f,.108f));
"""+receiver))
s=load(z)
s=s.replace('                if (detailed && lunger) wrist',"""                if(attackPhase>=0 && !armed && grab<=.01f)
                {
                    // Let the off hand trail the shoulder on the way in and catch up on recovery.
                    float trail=side<0 ? 1f : .23f;
                    float guard=armored?.38f:brute?.58f:fast?1.15f:1;
                    float wind=raised*trail*guard;
                    elbow+=new Vector3(side*.038f*wind,.044f*wind,-.035f*wind);
                    wrist.x+=side*(wind*.061f-reach*(ambusher?.046f:.021f));
                    wrist.y+=reach*(croucher?.072f:tracker?.041f:brute?-.031f:.014f)-.083f*wind;
                    wrist.z-=.066f*wind;
                }
                if (detailed && lunger) wrist""")
save(z,s)
shader='_Game/Resources/UndeadWear.shader'
original=(base/'Assets'/shader).read_text(encoding='utf-8-sig')
wear=original.replace('half light = max(.04',"""if (_Plate > .5)
                    {
                        float split = abs(p.x + .37*p.y - edge - .035) - .007;
                        if (_Wear >= 2) cut = min(cut,split + max(0,abs(p.y)-.165));
                        if (_Wear >= 3) cut = min(cut,abs(p.y+.085+edge)-.012);
                    }
                    half light = max(.04""")
assert wear!=original
(root/'Assets'/shader).write_text(wear,encoding='utf8')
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
s=s.replace('internal void FollowHandle(Vector3 worldPoint, Transform anchor)',"""private bool slidingGrip;
        internal bool OnRail => FollowingHandle && slidingGrip;
        internal void FollowHandle(Vector3 worldPoint, Transform anchor,bool sliding=false)""")
s=s.replace('handAnchor=anchor;', 'handAnchor=anchor; slidingGrip=sliding;')
s=s.replace('age >= ReachDuration','age >= (OnRail?.46f:ReachDuration)')
s=s.replace('blend = Mathf.Sin((age / ReachDuration) * Mathf.PI);',"""blend = OnRail
                ? Mathf.SmoothStep(0,1,age/.09f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.46f,age)))
                : Mathf.Sin((age / ReachDuration) * Mathf.PI);""")
s=s.replace('new Vector3(.062f, .377f, .170f)','new Vector3(.046f, .370f, .143f)')
s=s.replace('float angle = 62f * entry + 251f * turn + 47f * rise;',
    'float angle = 59f * entry + 247f * turn + 54f * rise;')
s=s.replace('int direction=IsWakingUp?',"""if(expression==ArenaModels.FaceExpression.Yawning)
                blink=Mathf.RoundToInt(7*Mathf.SmoothStep(0,1,Mathf.Min((Time.time-cinematicArmStarted)/.46f,(1.65f-Time.time+cinematicArmStarted)/.38f)));
            int direction=IsWakingUp?""")
s=s.replace('arena.Weapons.ShoulderRecoil : 0f);','arena.Weapons.ShoulderRecoil : 0f, arena);')
s=s.replace('new Vector3(.108f, .456f, .017f)','new Vector3(.103f, .451f, .010f)')
s=s.replace('internal float WakePitch =>', 'internal float DuvetHold => IsWakingUp?wakeRig.DuvetHold:0;\n        internal float WakePitch =>')
save(player,s)
wake='ArenaModels.WakeUp.cs'
s=load(wake).replace('float scanYaw = -46f * glanceLeft + 90f * glanceRight - 31f * settle;',
    'float scanYaw = -38f * glanceLeft + 76f * glanceRight - 28f * settle;')
s=s.replace('hem + new Vector3(0f, .014f, -.02f), Ease(t, 0f, .34f)',
    'hem + new Vector3(side*.007f, .030f, -.079f), Ease(t, 0f, .26f)')
s=s.replace('Ease(t, 1.26f, 1.96f)','Ease(t, 1.48f, 1.96f)')
s=s.replace('internal float Pitch {','internal float DuvetHold {get;private set;}\n            internal float Pitch {')
s=s.replace('float pull = Ease(t, .37f, 2.13f);','float pull = Ease(t, .37f, 2.13f);\n                DuvetHold=.5f*Ease(t,.13f,.38f)*(1-Ease(t,1.48f,1.78f));')
save(wake,s)
district='ArenaDistrict.cs'
save(district,load(district).replace('internal Transform Grip => movingPart;',
    'internal Transform Grip => movingPart;\n            internal bool SlidingGrip => doorSlide != 0;'))
session='EncounterSession.cs'
save(session,load(session).replace('interaction.container.Target,interaction.container.Grip);',
    'interaction.container.Target,interaction.container.Grip,interaction.container.SlidingGrip);'))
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
s=s.replace('private readonly Vector3[] graspVertices;',"""private static readonly Vector3[][] toolPoints=new Vector3[3][];
        private static readonly Vector3[][] toolNormals=new Vector3[3][];
        private Quaternion toolAngle;
        private bool grippingRail;
        private float coverWeight;
        private Vector2 toolWeight;
        private readonly Vector3[] graspVertices;""")
s=s.replace('                    for(int k=0;k<=8;k++)',"""                    for(int k=0;k<3;k++)
                    {
                        var tool=ArenaModels.TravelerHand(true,1,k+1);
                        toolPoints[k]=tool.vertices;
                        toolNormals[k]=tool.normals;
                        UnityEngine.Object.Destroy(tool);
                    }
                    for(int k=0;k<=8;k++)""")
s=s.replace('float fold = 0f)','float fold = 0f, Vector2 tools = default, Quaternion toolFrame = default, bool railGrip = false,float coverGrip=0)')
s=s.replace('if (!visible || (rightWrist','if (!visible || (coverGrip==coverWeight && tools==Vector2.zero && toolWeight==Vector2.zero && rightWrist')
s=s.replace('            folded = fold;',"""            toolWeight=tools;
            toolAngle=toolFrame;
            grippingRail=railGrip;
            coverWeight=coverGrip;
            folded = fold;""")
s=s.replace('            Vector3 handMirror =',"""            int tool=side>0?0:1;
            float weight=toolWeight[tool];
            if(tool==0 && grippingRail)tool=2;
            if(weight>0)
            {
                var orientation=toolAngle*Quaternion.LookRotation(-side*Vector3.right,Vector3.forward);
                handAngle=Quaternion.Slerp(handAngle,orientation,weight);
                handCenter=Vector3.Lerp(handCenter,wrist+toolAngle*Vector3.forward*.021f,weight);
            }
            Vector3 handMirror =""")
s=s.replace('                positions[start] = handCenter',"""                if(weight>0)
                {
                    point=Vector3.Lerp(point,toolPoints[tool][i],weight);
                    normal=Vector3.Slerp(normal,toolNormals[tool][i],weight);
                }
                positions[start] = handCenter""")
s=s.replace('            Vector3 handMirror = new(side, 1f, 1f);',"""            if(coverWeight>0)
            {
                handAngle=Quaternion.Slerp(handAngle,Quaternion.Euler(90,0,0),coverWeight);
                handCenter=Vector3.Lerp(handCenter,wrist+Vector3.forward*.021f,coverWeight);
            }
            if(yawn>0)
            {
                var cover=Quaternion.LookRotation(Vector3.back,new Vector3(-.86f,.51f,0));
                handAngle=Quaternion.Slerp(handAngle,cover,yawn);
                handCenter=Vector3.Lerp(handCenter,wrist+cover*Vector3.up*.021f,yawn);
            }
            Vector3 handMirror = new(side, 1f, 1f);""")
s=s.replace('                if (phoneGrip <= 0f || gripVertices == null) continue;',"""                // Ease the palm base toward the forearm axis before the wrist bends.
                float join=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.004f,-.044f,point.y));
                if(join>0 && i<122 && plant<=0)
                {
                    var wristTurn=Quaternion.FromToRotation(handAngle*Vector3.up,forearm);
                    var fallback=wrist+wristTurn*(handAngle*Vector3.Scale(point+Vector3.up*.021f,handMirror));
                    positions[start]=Vector3.Lerp(positions[start],fallback,join);
                    normals[start]=Vector3.Slerp(normals[start],wristTurn*normals[start],join);
                }
                if (phoneGrip <= 0f || gripVertices == null) continue;""")
save(arms,s)
controller='WeaponController.cs'
s=load(controller)
s=s.replace('                player.UpdatePhoneVisual(phone);',"""                Vector2 tools=default;
                var frame=gunModel.transform;
                Quaternion toolFrame=Quaternion.Inverse(body.rotation)*frame.rotation;
                if(player.OnRail && !loading && !attacking && !passivePose && !phone.HasValue &&
                    !usingItem && !Session.IsPlayerGrabbed && player.IsGrounded &&
                    player.HasReach(out Vector3 rail,out float hold))
                {
                    // Approach from the near side. The wrist stops short of the bar.
                    Vector3 target=body.InverseTransformPoint(rail)+new Vector3(.036f,0,-.050f);
                    var offset=target-TravelerRig.Shoulder;
                    var limited=TravelerRig.Shoulder+Vector3.ClampMagnitude(offset,.66f);
                    finalRight+=hold*(limited-(TravelerRig.Shoulder+
                        Vector3.ClampMagnitude(body.InverseTransformPoint(rail)-TravelerRig.Shoulder,.66f)));
                    tools.x=hold;
                    toolFrame=Quaternion.identity;
                }
                if(model==WeaponSettings.WeaponModel.Pistol && !hideWeapon && !firstPerson &&
                    !passivePose && !usingItem && !phone.HasValue && !player.HasReach(out _,out _) &&
                    !player.IsRolling && !player.IsTripping && !player.IsUsingObstacle && !Session.IsPlayerGrabbed &&
                    !player.IsClimbingLadder && player.IsGrounded && plant==Vector2.zero)
                {
                    tools.x=grasp.x;
                    tools.y=feed?reach:0;
                    var rightAnchor=frame.position+frame.rotation*new Vector3(.053f,-.061f,-.026f);
                    var leftAnchor=reloadAmmo.transform.position+frame.rotation*new Vector3(-.047f,-.018f,-.028f);
                    finalRight=Vector3.Lerp(finalRight,body.InverseTransformPoint(rightAnchor),tools.x);
                    finalLeft=Vector3.Lerp(finalLeft,body.InverseTransformPoint(leftAnchor),tools.y);
                }
                player.UpdatePhoneVisual(phone);""")
s=s.replace('yawn, grasp, plant, fold);','yawn, grasp, plant, fold,tools,toolFrame,player.OnRail && player.HasReach(out _,out _),player.DuvetHold*2);')
s=s.replace('                    phoneGrip = player.RemoteGrip;',"""                    phoneGrip = player.RemoteGrip;
                    if(player.IsWakingUp)grasp=Vector2.one*player.DuvetHold;""")
save(controller,s)
for name,checks in {
    models:['partial class ModelBuilder','FieldShoe(center','model.FieldLeg(hip','var points = coatRest;','model.PhoneEdge(first','model.PhoneEdge(thumbStart','model.WrapFinger','float height = ridge + r*r*'],
    env:['model.Masonry(center,extent','Steam-bent teak'],
    hotel:['model.ClosetFront(sliding)','model.Masonry(center,size'],
    z:['model.Coat(kind','model.Infected(origin','float wind=raised*trail*guard'],
    vision:['ambient * new Color(.91f,.86f,.82f)'],
    wake:['DuvetHold=.5f','side*.007f, .030f, -.079f'],
    player:['ArenaModels.CoastFeatures','CopyPropertiesFromMaterial','blend = OnRail','OnRail?.46f','0f, arena);','blink=Mathf.RoundToInt(7'],
    arms:['.045f, .043f, .041f, .039f','toolWeight=tools','point,toolPoints','var wristTurn','grippingRail=railGrip'],
    controller:['fold,tools,toolFrame','player.OnRail','tools.y=feed','player.DuvetHold*2'],
    session:['interaction.container.Grip,interaction.container.SlidingGrip'],
    rig:['float edge=.145f*.88f','EncounterSession ground = null','foot.Grade=grade','stairStride=stairs!=null','Traveler (stair hold)']
}.items():
    for check in checks:
        if check not in load(name): raise ValueError(f'Campaign source changed: {name} {check}')
print('Coast campaign staged')
if (root/'survey').exists() or (root/'survey-manual').exists():
    enemy='EnemyController.cs'
    hit='                            session.Incoming(position);'
    assert load(enemy).count(hit)==1
    save(enemy,load(enemy).replace(hit,'''                            {
                                Debug.Log($"Strike frame={Time.frameCount} progress={progress:F4} armed={HasWeapon}");
                                session.Incoming(position);
                            }'''))
    save('Survey.cs',Path(__file__).with_name('Survey.cs').read_text(encoding='utf-8-sig'))
elif (scripts/'Survey.cs').exists():
    save('Survey.cs','// No test runner in the interactive build.\n')
