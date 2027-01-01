using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

namespace Suite501
{
    // Runs only in the disposable project created by review.ps1.
    public static class PreviewBuild
    {
        [Serializable] class Surface
        {
            public string name;
            public float[] color;
            public float rough, metal, light;
        }
        [Serializable] class Palette { public Surface[] items; }

        public static void Run()
        {
            if (!File.Exists("review-project")) throw new Exception("Use review.ps1");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var palette = JsonUtility.FromJson<Palette>(File.ReadAllText("Assets/Surfaces.json"));
            var wood=Grain("Timber",true);
            var cloth=Grain("Weave",false);
            var materials = palette.items.ToDictionary(s => s.name, s =>
            {
                string path="Assets/"+s.name+".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!m)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = s.name };
                    AssetDatabase.CreateAsset(m,path);
                }
                var tint = new Color(s.color[0], s.color[1], s.color[2]);
                m.color = tint.gamma;
                m.SetFloat("_Metallic",s.metal);
                m.SetFloat("_Smoothness",Mathf.Min(s.metal>0?.8f:.39f,1f-s.rough));
                bool timber=s.name.StartsWith("Ash ") || s.name=="American walnut" || s.name=="Fumed oak";
                bool fabric=s.rough>.69f || s.name=="Waxed canvas" || s.name=="Twill";
                if(timber || fabric)
                {
                    m.SetTexture("_BaseMap",timber?wood:cloth);
                    m.color=(tint*1.18f).gamma;
                }
                if(s.metal==0 && s.name!="Iris" && s.name!="Pupil")
                {
                    m.SetFloat("_SpecularHighlights",0);
                    m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                }
                m.SetFloat("_Cull",0);
                if (s.light > 0 || s.name.StartsWith("Haze") || s.name=="Bay")
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor",tint*(s.light>0?s.light:1.6f));
                }
                EditorUtility.SetDirty(m);
                return m;
            });
            GameObject Model(string key)
            {
                string path = "Assets/"+key+".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = key=="Visitor"? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                importer.importAnimation=false;
                importer.meshCompression=ModelImporterMeshCompression.Off;
                importer.isReadable=true;
                importer.SaveAndReimport();
                var root = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                root.name=key;
                var meshIndex=0;
                foreach(var r in root.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials = r.sharedMaterials.Select(m => materials[m.name]).ToArray();
                    if(r.sharedMaterials.Any(m=>m.GetTexture("_BaseMap")==wood || m.GetTexture("_BaseMap")==cloth))
                    {
                        var filter=r.GetComponent<MeshFilter>();
                        var skinned=r as SkinnedMeshRenderer;
                        var source=skinned?skinned.sharedMesh:filter.sharedMesh;
                        var mesh=UnityEngine.Object.Instantiate(source);
                        var p=mesh.vertices;
                        var uv=new Vector2[p.Length];
                        bool floor=r.name.StartsWith("Staggered");
                        for(int i=0;i<p.Length;i++)
                        {
                            var q=r.transform.TransformPoint(p[i]);
                            uv[i]=floor?new Vector2(q.x,q.z)*.84f:
                                skinned?new Vector2(q.x+q.z*.62f,q.y)*3f:
                                new Vector2(q.z+q.x*.56f,q.y+q.x*.38f)*1.6f;
                        }
                        mesh.uv=uv;
                        AssetDatabase.CreateAsset(mesh,"Assets/"+key+"UV"+meshIndex+++".asset");
                        if(skinned)skinned.sharedMesh=mesh;
                        else filter.sharedMesh=mesh;
                    }
                    if (r.bounds.size.magnitude>40f) r.shadowCastingMode=ShadowCastingMode.Off;
                }
                return root;
            }
            var hotel=Model("Suite");
            var traveler=Model("Visitor");
            var skin=traveler.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones=traveler.GetComponentsInChildren<Transform>();
            if (!skin || skin.bones.Length<12 || bones.All(b=>b.name!="LeftFoot"))
                throw new Exception("Incomplete rig");
            skin.updateWhenOffscreen=true;
            Debug.Log($"501 skin={skin.sharedMesh.vertexCount} bind={skin.bones.Length} bounds={skin.bounds} room={hotel.GetComponentsInChildren<Renderer>().Length}");
            if (Mathf.Abs(skin.bounds.size.y-1.78f)>.14f) throw new Exception("FBX scale drift");
            var cam=new GameObject("Review camera",typeof(Camera)).GetComponent<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.83f,.91f,.965f);
            cam.nearClipPlane=.025f;
            cam.farClipPlane=1600;
            cam.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            var viewer=cam.gameObject.AddComponent<SuiteViewer>();
            viewer.actor=traveler.transform;
            viewer.room=hotel.transform;
            viewer.skin=skin;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.86f,.903f,1);
            RenderSettings.ambientEquatorColor=new Color(.74f,.706f,.66f);
            RenderSettings.ambientGroundColor=new Color(.56f,.47f,.398f);
            var sun=Lamp(Vector3.zero,1.06f,0,new Color(1f,.925f,.81f));
            sun.type=LightType.Directional;
            sun.transform.forward=new Vector3(.36f,-.365f,1);
            sun.shadows=LightShadows.Soft;
            sun.shadowBias=.015f;
            sun.shadowNormalBias=.12f;
            RenderSettings.sun=sun;
            foreach(float z in new[]{-1.51f,1.71f})
                Lamp(new Vector3(2.53f,1.235f,z),.31f,2.1f,new Color(1,.745f,.46f));
            Lamp(new Vector3(-2.82f,1.162f,-.9f),.29f,1.9f,new Color(1,.79f,.51f));
            Lamp(new Vector3(0,2.25f,-2.95f),1.12f,6,new Color(.77f,.9f,1));
            Lamp(new Vector3(-1,2.23f,1.9f),.82f,5.7f,new Color(1,.87f,.74f));
            RenderSettings.ambientIntensity=.75f;
            var probe=new GameObject("Room reflections").AddComponent<ReflectionProbe>();
            probe.transform.position=new Vector3(-1.5f,1.5f,-.3f);
            probe.size=new Vector3(8,4,8);
            probe.boxProjection=true;
            probe.mode=ReflectionProbeMode.Realtime;
            probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            EditorSceneManager.SaveScene(scene,"Assets/Study.unity");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{"Assets/Study.unity"},target=BuildTarget.StandaloneWindows64,
                locationPathName="Player/Seaview501.exe",options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Study build failed");
        }

        static Texture2D Grain(string key,bool wood)
        {
            const int n=256;
            var data=new Color32[n*n];
            var random=new System.Random(501);
            for(int j=0;j<n;j++)
            for(int i=0;i<n;i++)
            {
                float u=i/(float)n,v=j/(float)n;
                float wave=.016f*Mathf.Sin(6.283f*v+3f*u)+.008f*Mathf.Cos(12.566f*v);
                float grain=Mathf.PerlinNoise((u+wave)*41,v*2)*.56f+Mathf.PerlinNoise((u+wave)*151,v*7)*.44f;
                float t=wood?.56f+.63f*grain:.84f+.04f*Mathf.Sin(i*Mathf.PI/2)+.045f*Mathf.Cos(j*Mathf.PI/2);
                t+=.057f*((float)random.NextDouble()-.5f);
                data[j*n+i]=new Color(t,t,t);
            }
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name=key,anisoLevel=4};
            tex.SetPixels32(data);
            tex.Apply();
            AssetDatabase.CreateAsset(tex,"Assets/"+key+".asset");
            return tex;
        }

        static Light Lamp(Vector3 at,float power,float range,Color tint)
        {
            var l=new GameObject("Studio light",typeof(Light)).GetComponent<Light>();
            l.type=LightType.Point;
            l.transform.position=at;
            l.intensity=power;
            l.range=Mathf.Max(.1f,range);
            l.color=tint;
            return l;
        }
    }
}
