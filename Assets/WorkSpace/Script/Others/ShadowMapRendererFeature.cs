using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class ShadowMapRendererFeature : ScriptableRendererFeature
{
    public Material shadowCasterMaterial;
    public int shadowMapSize = 2048;

    [Header("影の範囲(カスケード共通)")]
    public Vector3 focusPoint = new Vector3(0f, 1f, 0f);
    public float lightDistance = 20f;
    public float nearPlane = 0.1f;
    public float farPlane = 60f; // ライトからどれだけ離れた範囲までシャドウマップに深度を焼き込むか
    public float shadowBiasWorld = 0.03f; // ワールド空間でのシャドウバイアス(メートル)

    [Header("カスケードごとの範囲")]
    public float orthoSizeNear = 3f;   // 近景カスケードの影の範囲
    public float orthoSizeFar = 15f;   // 遠景カスケードの影の範囲


    ShadowMapPass shadowPass;

    public override void Create()
    {
        shadowPass = new ShadowMapPass(shadowCasterMaterial, shadowMapSize);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (shadowPass == null || shadowCasterMaterial == null) return;

        shadowPass.SetShadowVolume(orthoSizeNear, orthoSizeFar, lightDistance, nearPlane, farPlane, focusPoint, shadowBiasWorld);
        renderer.EnqueuePass(shadowPass);
    }

    protected override void Dispose(bool disposing)
    {
        shadowPass?.Dispose();
    }

    class ShadowMapPass : ScriptableRenderPass
    {
        const int CascadeCount = 2;

        Material shadowCasterMaterial;
        int shadowMapSize;
        RTHandle[] shadowMapHandles = new RTHandle[CascadeCount];

        float orthoSizeNear, orthoSizeFar, lightDistance, nearPlane, farPlane;
        float shadowBiasWorld;
        Vector3 focusPoint;

        static readonly int[] ShadowMapIds =
        {
            Shader.PropertyToID("_ShadowMap_0"),
            Shader.PropertyToID("_ShadowMap_1")
        };
        static readonly string[] MatrixNames =
        {
            "_LightViewProjMatrix_0",
            "_LightViewProjMatrix_1"
        };

        class PassData
        {
            public RendererListHandle rendererListHandle;
            public Matrix4x4 lightViewProjMatrix;
            public float shadowMapSize;
            public int cascadeIndex;
            public float shadowBiasNdc;
        }

        public ShadowMapPass(Material material, int size)
        {
            shadowCasterMaterial = material;
            shadowMapSize = size;
            renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;
        }

        public void SetShadowVolume(float sizeNear, float sizeFar, float dist, float near, float far, Vector3 focus, float biasWorld)
        {
            orthoSizeNear = sizeNear;
            orthoSizeFar = sizeFar;
            lightDistance = dist;
            nearPlane = near;
            farPlane = far;
            focusPoint = focus;
            shadowBiasWorld = biasWorld;
        }

        Matrix4x4 ComputeLightViewProjMatrix(UniversalLightData lightData, float orthoSize)
        {
            int idx = lightData.mainLightIndex;
            if (idx < 0) return Matrix4x4.identity;

            Transform lt = lightData.visibleLights[idx].light.transform;
            Vector3 lightDir = lt.forward;
            Vector3 lightPos = focusPoint - lightDir * lightDistance;

            // ライトが真下を向くとVector3.upと平行になり行列が破綻するため回避
            Vector3 up = Mathf.Abs(Vector3.Dot(lightDir, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;

            // LookAtの逆行列 + Z反転 = 正しいView行列
            Matrix4x4 lookMatrix = Matrix4x4.LookAt(lightPos, focusPoint, up);
            Matrix4x4 view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * lookMatrix.inverse;

            // プラットフォームに合わせた投影行列へ変換
            Matrix4x4 proj = Matrix4x4.Ortho(-orthoSize, orthoSize, -orthoSize, orthoSize, nearPlane, farPlane);
            proj = GL.GetGPUProjectionMatrix(proj, true);

            return proj * view;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameContext)
        {
            UniversalRenderingData renderingData = frameContext.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameContext.Get<UniversalCameraData>();
            UniversalLightData lightData = frameContext.Get<UniversalLightData>();

            for (int c = 0; c < CascadeCount; c++)
            {
                RecordCascade(renderGraph, c, renderingData, cameraData, lightData);
            }
        }

        void RecordCascade(RenderGraph renderGraph, int c,
            UniversalRenderingData renderingData, UniversalCameraData cameraData, UniversalLightData lightData)
        {
            var desc = new RenderTextureDescriptor(shadowMapSize, shadowMapSize, RenderTextureFormat.Depth, 24);
            RenderingUtils.ReAllocateHandleIfNeeded(ref shadowMapHandles[c], desc, name: "_ShadowMap_" + c);
            TextureHandle shadowMapTex = renderGraph.ImportTexture(shadowMapHandles[c]);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("ShadowMapPass_" + c, out var passData))
            {
                var shaderTagsList = new List<ShaderTagId> { new ShaderTagId("UniversalForward") };
                var filterSettings = new FilteringSettings(RenderQueueRange.opaque);

                var drawSettings = RenderingUtils.CreateDrawingSettings(
                    shaderTagsList, renderingData, cameraData, lightData, SortingCriteria.CommonOpaque);
                drawSettings.overrideMaterial = shadowCasterMaterial;

                var rendererListParams = new RendererListParams(renderingData.cullResults, drawSettings, filterSettings);
                passData.rendererListHandle = renderGraph.CreateRendererList(rendererListParams);

                passData.cascadeIndex = c;
                passData.shadowMapSize = shadowMapSize;
                passData.lightViewProjMatrix = ComputeLightViewProjMatrix(lightData, c == 0 ? orthoSizeNear : orthoSizeFar);
                passData.shadowBiasNdc = shadowBiasWorld / (farPlane - nearPlane);

                builder.UseRendererList(passData.rendererListHandle);
                builder.SetRenderAttachmentDepth(shadowMapTex, AccessFlags.Write);
                builder.SetGlobalTextureAfterPass(shadowMapTex, ShadowMapIds[c]);
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);

                builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
                {
                    // ShadowCaster.shaderが使う行列(このパスの描画中だけ有効であればよい)
                    context.cmd.SetGlobalMatrix("_LightViewProjMatrix", data.lightViewProjMatrix);
                    // ToonOriginal側が使うカスケード別の行列
                    context.cmd.SetGlobalMatrix(MatrixNames[data.cascadeIndex], data.lightViewProjMatrix);

                    float s = data.shadowMapSize;
                    context.cmd.SetGlobalVector("_ShadowMapTexelSize", new Vector4(1f / s, 1f / s, s, s));
                    context.cmd.SetGlobalFloat("_CustomShadowBias", data.shadowBiasNdc);

                    context.cmd.ClearRenderTarget(RTClearFlags.Depth, Color.clear, 1f, 0);
                    context.cmd.DrawRendererList(data.rendererListHandle);
                });
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < CascadeCount; i++)
            {
                shadowMapHandles[i]?.Release();
            }
        }
    }
}