using System.Collections.Generic;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    readonly Dictionary<Sprite, Vector4> poseGrades = new();
    static readonly float[] CoatHues = { .01f, .79f, .62f };

    void RegisterBoyPoseGrades(int role, Sprite[] poses)
    {
        bool oliveSource = role == 1 && actors[role].bodySprite == null;
        Sprite reference = oliveSource && poses[3] != null ? poses[3] : poses[0];
        foreach (var pose in poses)
            RegisterPoseGrade(pose, reference, CoatHues[role], oliveSource && pose == poses[0]);
    }

    void RegisterPoseGrade(Sprite pose, Sprite reference, float hue, bool recolorOlive = false)
    {
        if (pose == null || reference == null || pose == reference || poseGrades.ContainsKey(pose)) return;
        if (!SampleFabric(pose,hue,recolorOlive,out var source) || !SampleFabric(reference,hue,false,out var target)) return;
        float contrast=Mathf.Clamp(target.y/Mathf.Max(.025f,source.y),.55f,1.55f);
        float offset=target.x-source.x*contrast;
        float saturation=Mathf.Clamp(target.z/Mathf.Max(.025f,source.z),.40f,1.60f);
        poseGrades.Add(pose,new Vector4(contrast,offset,saturation,0));
    }

    static bool SampleFabric(Sprite sprite, float hue, bool recolorOlive, out Vector3 statistics)
    {
        statistics=default;
        var texture=sprite.texture;
        if (!texture.isReadable) return false;
        var pixels=texture.GetPixels32();
        var rect=sprite.rect;
        var luminance=new List<float>();
        float chroma=0;
        int stride=Mathf.Max(2,Mathf.RoundToInt(rect.height/100));
        for (int y=(int)(rect.y+rect.height*.30f); y<rect.y+rect.height*.69f; y+=stride)
        for (int x=(int)rect.x; x<rect.xMax; x+=stride)
        {
            Color32 sample=pixels[y*texture.width+x];
            if (sample.a<230) continue;
            Color pixel=sample;
            float u=(float)x/texture.width, v=(float)y/texture.height;
            if (recolorOlive && u>.675f && v>.322f && v<.61f && !(u>.81f && u<.90f && v>.48f) &&
                pixel.g>pixel.b*1.10f && pixel.r>pixel.b*1.10f && pixel.r<pixel.g*1.25f)
            {
                float grey=FabricLuminance(pixel);
                pixel=new Color(grey*1.18f,grey*.65f,grey*1.40f);
            }
            Color.RGBToHSV(pixel,out float h,out float s,out float value);
            if (s<.18f || Mathf.Abs(Mathf.DeltaAngle(h*360,hue*360))>32 || value<.07f) continue;
            luminance.Add(FabricLuminance(pixel));
            chroma+=value*s;
        }
        if (luminance.Count<20) return false;
        luminance.Sort();
        int count=luminance.Count;
        statistics=new Vector3(luminance[count/2],luminance[count*4/5]-luminance[count/5],chroma/count);
        return true;
    }

    static float FabricLuminance(Color color) => color.r*.299f+color.g*.587f+color.b*.114f;

    void SetGradedSprite(SpriteRenderer renderer, Sprite sprite, bool recolorOlive, Sprite standing = null)
    {
        if (renderer.sprite==sprite) return;
        renderer.sprite=sprite;
        Material material=renderer.sharedMaterial;
        if (material==null || !material.HasProperty("_PoseGrade")) return;
        Vector4 neutral = new Vector4(1,0,1,0);
        Vector4 grade = sprite != null && poseGrades.TryGetValue(sprite, out var poseGrade) ? poseGrade : neutral;
        if (sprite != null && crouchFaceStarts.TryGetValue(sprite.texture, out float faceStart))
            grade.w = faceStart;
        material.SetVector("_PoseGrade", grade);
        material.SetVector("_FaceGrade", grade.w > 0 && standing != null && poseGrades.TryGetValue(standing, out var standingGrade)
            ? standingGrade : neutral);
        material.SetFloat("_Purple",recolorOlive ? 1 : 0);
    }
}
