using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace ZombieSurvivor
{
    public sealed class TravelerFillRendererFeature : ScriptableRendererFeature
    {
        public Material SightMaterial;
        private TravelerFillPass fillPass;
        private FinishPass finish;

        public override void Create()
        {
            finish = new FinishPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            finish.ConfigureInput(ScriptableRenderPassInput.Depth);
            fillPass = new TravelerFillPass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (SightMaterial == null || !camera.TryGetComponent<FollowCamera>(out _)) return;
            fillPass.Material = SightMaterial;
            renderer.EnqueuePass(fillPass);
            if (!VisualTrial.Lighting) return;
            finish.Material = SightMaterial;
            renderer.EnqueuePass(finish);
        }

        private sealed class FinishPass : ScriptableRenderPass
        {
            public Material Material;
            private sealed class Data
            {
                public Material material;
                public TextureHandle source;
                public int pass;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                int index = Material.FindPass("DistrictFinish");
                if (index < 0 || res.isActiveTargetBackBuffer || !res.cameraDepthTexture.IsValid()) return;
                var desc = graph.GetTextureDesc(res.activeColorTexture);
                desc.name = "District colour";
                desc.clearBuffer = false;
                var output = graph.CreateTexture(desc);
                using var builder = graph.AddRasterRenderPass<Data>("District finish", out var data);
                data.material = Material;
                data.pass = index;
                data.source = res.activeColorTexture;
                builder.UseTexture(data.source);
                builder.UseTexture(res.cameraDepthTexture);
                builder.SetRenderAttachment(output, 0);
                builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1,1,0,0), d.material, d.pass));
                res.cameraColor = output;
            }
        }

        private sealed class TravelerFillPass : ScriptableRenderPass
        {
            private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
            private static readonly int TravelerPalette = Shader.PropertyToID("_TravelerPalette");
            private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            private readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
            private static readonly int FillReduction = Shader.PropertyToID("_FillReduction");
            public Material Material;

            private sealed class PassData
            {
                public Mesh Mesh;
                public Mesh Arms;
                public Mesh Weapon;
                public Matrix4x4 WeaponTransform;
                public Mesh Furniture;
                public Matrix4x4 FurnitureTransform;
                public Mesh Loot;
                public Matrix4x4 LootTransform;
                public Mesh Flashlight;
                public Matrix4x4 FlashlightTransform;
                public Matrix4x4 Transform;
                public Material Material;
                public MaterialPropertyBlock Properties;
                public MaterialPropertyBlock PropProperties;
                public int PassIndex;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var follow = frameData.Get<UniversalCameraData>().camera.GetComponent<FollowCamera>();
                if (follow.target == null || !follow.target.TryGetComponent<PlayerController>(out var player)
                    || player.BodyVisual == null || !player.BodyVisual.TryGetComponent<MeshFilter>(out var filter)
                    || !player.BodyVisual.TryGetComponent<MeshRenderer>(out var body)
                    || !body.enabled || !body.gameObject.activeInHierarchy || filter.sharedMesh == null
                    || body.sharedMaterial == null) return;

                bool showTraveler = follow.Mode != FollowCamera.CameraMode.FirstPerson && !body.forceRenderingOff;
                MeshFilter loot = follow.Session?.NearbyRevealedItem();
                MeshFilter flashlight = follow.Session?.Vision.VisibleFlashlight;
                if (!showTraveler && loot == null && flashlight == null) return;
                int passIndex = Material.FindPass("TravelerFill");
                Texture palette = body.sharedMaterial.GetTexture(BaseMap);
                if (passIndex < 0 || palette == null) return;

                var resources = frameData.Get<UniversalResourceData>();
                using var builder = renderGraph.AddRasterRenderPass<PassData>("Traveler fill", out var data);
                properties.SetTexture(TravelerPalette, palette);
                properties.SetFloat(FillReduction, VisualTrial.FillReduction);
                props.SetTexture(TravelerPalette, palette);
                data.PropProperties = props;
                data.Mesh = showTraveler ? filter.sharedMesh : null;
                data.Arms = showTraveler ? player.Arms?.Filter.sharedMesh : null;
                if (showTraveler && player.TryGetComponent<WeaponController>(out var weapons) && weapons.VisibleWeapon is MeshFilter weapon && weapon != null)
                {
                    data.Weapon = weapon.sharedMesh;
                    data.WeaponTransform = weapon.transform.localToWorldMatrix;
                }
                if (showTraveler && player.UsedFurniture is MeshFilter furniture && furniture != null)
                {
                    data.Furniture = furniture.sharedMesh;
                    data.FurnitureTransform = furniture.transform.localToWorldMatrix;
                }
                if (loot != null)
                {
                    data.Loot = loot.sharedMesh;
                    data.LootTransform = loot.transform.localToWorldMatrix;
                }
                if (flashlight != null)
                {
                    data.Flashlight = flashlight.sharedMesh;
                    data.FlashlightTransform = flashlight.transform.localToWorldMatrix;
                }
                data.Transform = body.localToWorldMatrix;
                data.Material = Material;
                data.Properties = properties;
                data.PassIndex = passIndex;
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                builder.SetRenderFunc(static (PassData pass, RasterGraphContext context) =>
                {
                    if (pass.Mesh != null)
                        context.cmd.DrawMesh(pass.Mesh, pass.Transform, pass.Material, 0, pass.PassIndex, pass.Properties);
                    if (pass.Arms != null)
                        context.cmd.DrawMesh(pass.Arms, pass.Transform, pass.Material, 0, pass.PassIndex, pass.Properties);
                    if (pass.Weapon != null)
                        context.cmd.DrawMesh(pass.Weapon, pass.WeaponTransform, pass.Material, 0, pass.PassIndex, pass.Properties);
                    if (pass.Furniture != null)
                        context.cmd.DrawMesh(pass.Furniture, pass.FurnitureTransform, pass.Material, 0, pass.PassIndex, pass.PropProperties);
                    if (pass.Loot != null)
                        context.cmd.DrawMesh(pass.Loot, pass.LootTransform, pass.Material, 0, pass.PassIndex, pass.PropProperties);
                    if (pass.Flashlight != null)
                        context.cmd.DrawMesh(pass.Flashlight, pass.FlashlightTransform, pass.Material, 0, pass.PassIndex, pass.PropProperties);
                });
            }
        }
    }
}
