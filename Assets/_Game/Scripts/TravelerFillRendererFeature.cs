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

        public override void Create()
        {
            fillPass = new TravelerFillPass
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (SightMaterial == null || !camera.TryGetComponent<FollowCamera>(out var follow)
                || follow.Mode == FollowCamera.CameraMode.FirstPerson) return;
            fillPass.Material = SightMaterial;
            renderer.EnqueuePass(fillPass);
        }

        private sealed class TravelerFillPass : ScriptableRenderPass
        {
            private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
            private static readonly int TravelerPalette = Shader.PropertyToID("_TravelerPalette");
            private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
            public Material Material;

            private sealed class PassData
            {
                public Mesh Mesh;
                public Matrix4x4 Transform;
                public Material Material;
                public MaterialPropertyBlock Properties;
                public int PassIndex;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var follow = frameData.Get<UniversalCameraData>().camera.GetComponent<FollowCamera>();
                if (follow.target == null || !follow.target.TryGetComponent<PlayerController>(out var player)
                    || player.BodyVisual == null || !player.BodyVisual.TryGetComponent<MeshFilter>(out var filter)
                    || !player.BodyVisual.TryGetComponent<MeshRenderer>(out var body)
                    || !body.enabled || !body.gameObject.activeInHierarchy || body.forceRenderingOff || filter.sharedMesh == null
                    || body.sharedMaterial == null) return;

                int passIndex = Material.FindPass("TravelerFill");
                Texture palette = body.sharedMaterial.GetTexture(BaseMap);
                if (passIndex < 0 || palette == null) return;

                var resources = frameData.Get<UniversalResourceData>();
                using var builder = renderGraph.AddRasterRenderPass<PassData>("Traveler fill", out var data);
                properties.SetTexture(TravelerPalette, palette);
                data.Mesh = filter.sharedMesh;
                data.Transform = body.localToWorldMatrix;
                data.Material = Material;
                data.Properties = properties;
                data.PassIndex = passIndex;
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                builder.SetRenderFunc(static (PassData pass, RasterGraphContext context) =>
                    context.cmd.DrawMesh(pass.Mesh, pass.Transform, pass.Material, 0, pass.PassIndex, pass.Properties));
            }
        }
    }
}
