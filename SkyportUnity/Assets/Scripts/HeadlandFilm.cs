using UnityEngine;

// One camera, including the capital, interiors, prologue and mine. IMGUI is
// composited afterwards so type, gauges and danger icons remain ungraded.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class HeadlandFilm : MonoBehaviour {
    Camera lens;
    Material film;
    int grade;
    bool shafts;
    bool requestedDepth;
    static readonly int Bloom = Shader.PropertyToID("_BloomTex");
    static readonly int Air = Shader.PropertyToID("_CanopyAir");
    static readonly int Scene = Shader.PropertyToID("_Atmosphere");
    static readonly int Sun = Shader.PropertyToID("_LightOnScreen");

    public void Configure(int quality) {
        if (!lens) lens = GetComponent<Camera>();
        if (!film) {
            var shader = Resources.Load<Shader>("Headland/Film");
            if (!shader || !shader.isSupported) { enabled = false; return; }
            film = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        grade = quality;
        enabled = quality != 0;
        // Depth prepass is optional. Do not drop a depth flag set by another effect.
        if (grade == 2 && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth)) {
            if ((lens.depthTextureMode & DepthTextureMode.Depth) == 0) {
                requestedDepth = true;
                lens.depthTextureMode |= DepthTextureMode.Depth;
            }
        } else DropDepth();
    }
    void DropDepth() {
        if (requestedDepth && lens) lens.depthTextureMode &= ~DepthTextureMode.Depth;
        requestedDepth = false;
    }
    public void SetLight(bool cave, bool room, float night, float sunset, Vector3 sun,bool valley) {
        if (!film || !enabled) return;
        shafts=valley && grade==2 && (lens.depthTextureMode&DepthTextureMode.Depth)!=0 && !cave && !room && night<.66f;
        if(shafts){
            float slope=Mathf.Tan(lens.fieldOfView*Mathf.Deg2Rad*.5f);
            film.SetVector("_RayRight",lens.transform.right*(slope*lens.aspect));
            film.SetVector("_RayUp",lens.transform.up*slope);
            film.SetVector("_RayFront",lens.transform.forward);
            film.SetVector("_Eye",lens.transform.position);
            film.SetVector("_ToSun",sun);
        }
        var p = lens.WorldToViewportPoint(lens.transform.position + sun * 50);
        film.SetVector(Sun, new Vector4(p.x,p.y,p.z>0 && !cave && !room ? Mathf.Clamp01(sun.y*9) : 0, room ? 1 : 0));
        film.SetVector(Scene, new Vector4(cave ? 1 : 0,night,sunset,
            grade==2 && (lens.depthTextureMode & DepthTextureMode.Depth)!=0 ? 1 : 0));
    }
    void OnRenderImage(RenderTexture src, RenderTexture dst) {
        if (!film) { Graphics.Blit(src,dst);return; }
        int w = Mathf.Max(2,src.width/4), h = Mathf.Max(2,src.height/4);
        RenderTexture bright = RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        RenderTexture veil = RenderTexture.GetTemporary(Mathf.Max(w/2,1),Mathf.Max(h/2,1),0,RenderTextureFormat.ARGB32);
        RenderTexture air=null;
        try {
            bright.filterMode=veil.filterMode=FilterMode.Bilinear;
            bright.wrapMode=veil.wrapMode=TextureWrapMode.Clamp;
            Graphics.Blit(src,bright,film,0);
            Graphics.Blit(bright,veil,film,1);
            film.SetTexture(Bloom,veil);
            if(shafts){
                air=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
                air.filterMode=FilterMode.Bilinear;air.wrapMode=TextureWrapMode.Clamp;
                Graphics.Blit(src,air,film,3);
                film.SetTexture(Air,air);
            } else film.SetTexture(Air,Texture2D.blackTexture);
            Graphics.Blit(src,dst,film,2);
        } finally {
            RenderTexture.ReleaseTemporary(veil);
            if(air)RenderTexture.ReleaseTemporary(air);
            RenderTexture.ReleaseTemporary(bright);
        }
    }
    void OnDisable() => DropDepth();
    void OnDestroy() { if(film) Destroy(film); }
}
