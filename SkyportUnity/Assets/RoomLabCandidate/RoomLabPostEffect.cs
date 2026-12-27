using UnityEngine;
[RequireComponent(typeof(Camera))] public sealed class RoomLabPostEffect : MonoBehaviour {
 public Shader sourceShader; public float exposure=1.35f,ao=.7f,radius=.23f; private Material material;
 void OnEnable(){GetComponent<Camera>().depthTextureMode|=DepthTextureMode.DepthNormals;if(!sourceShader)sourceShader=Shader.Find("Hidden/RoomLabFilmAO");if(sourceShader&&sourceShader.isSupported)material=new Material(sourceShader);}
 void OnRenderImage(RenderTexture src,RenderTexture dst){if(material){material.SetFloat("_Exposure",exposure);material.SetFloat("_AO",ao);material.SetFloat("_Radius",radius);Graphics.Blit(src,dst,material);}else Graphics.Blit(src,dst);}
 void OnDestroy(){if(material)Destroy(material);}
}
