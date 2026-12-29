using UnityEngine;
using V=UnityEngine.Vector3;

public partial class Pass {
    HeadlandFilm film;
    static readonly int ScenicGrade=Shader.PropertyToID("_ScenicGrade");
    void LandscapeSurfaces(){
        void Load(string uniform,string map) {
            var texture=Resources.Load<Texture2D>("Headland/"+map);
            if(texture) Shader.SetGlobalTexture(uniform,texture);
        }
        Load("_Flagstones","cobblestone_floor_05");
        Load("_PavingRelief","cobblestone_floor_05_nor_gl");
        Load("_WildPaving","cobblestone_floor_07");
        Load("_Lichen","mossy_rock");
        Load("_LichenRelief","mossy_rock_nor_gl");
        Load("_Bark","bark_willow_02");
        Load("_BarkRelief","bark_willow_02_nor_gl");
        Load("_Oak","weathered_brown_planks");
        Load("_OakRelief","weathered_brown_planks_nor_gl");
        Load("_Sward","leafy_grass");
        Load("_Verge","grass_path_2");
        film=cam.gameObject.AddComponent<HeadlandFilm>();
    }
    void SetScenery(int q) {
        Shader.SetGlobalFloat(ScenicGrade,q);
        if(film) film.Configure(q);
        if(gardenDress) gardenDress.gameObject.SetActive(q>0);
    }
    static readonly int HarborFocus=Shader.PropertyToID("_HarborFocus");
    static readonly int SightLine=Shader.PropertyToID("_SkyportSight");
    void LightScenery() {
        // A resident crossing the short line to the lens must not cover Mio.
        Vector3 p=hero.position;
        bool follow=!nativeTitle&&!PrologueActive&&!inspect&&!aboard&&!FishingActive&&!bucketMenu
            &&(InQuarry||CapitalExploring||!Inside);
        Shader.SetGlobalVector(SightLine,new Vector4(p.x,p.y-lift,p.z,follow?1:0));
        Shader.SetGlobalVector(HarborFocus,new Vector4(p.x,p.y,p.z,
            !InQuarry&&!PrologueActive&&!inspect&&(CapitalExploring||p.z< -5)?1:0));
        if(film && film.enabled)
            film.SetLight(InQuarry, !InQuarry&&!CapitalExploring&&Inside,
                InQuarry?0:capitalNight,InQuarry?0:capitalTwilight,capitalSunDir,!CapitalExploring&&!PrologueActive&&hero.position.z> -14&&hero.position.x<23);
        if(gardenDress) {
            bool on=tier>0&&!CapitalExploring&&!InQuarry&&!PrologueActive;
            if(gardenDress.gameObject.activeSelf!=on)gardenDress.gameObject.SetActive(on);
        }
    }
    Transform gardenDress;
}
