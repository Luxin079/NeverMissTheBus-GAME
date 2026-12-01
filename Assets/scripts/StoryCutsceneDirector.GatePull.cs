using System.Collections;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    bool gatePullActive;

    IEnumerator PullEstateGate()
    {
        SetPlayerControl(false);
        seatedDialogueCamera=false;
        gatePullActive=true;
        Vector3 forward=EstateForward;
        Vector3 center=estateGate.position;
        SetCamera(center-forward*6.15f+Vector3.up*1.63f,center+Vector3.up*1.32f,true);
        var pullSprites=CreateGatePullSprites();
        var boys=new Transform[3];
        var hands=new Transform[3,2];
        var sleeves=new Transform[3,2];
        var cuffs=StationMaterial(new Color(.065f,.073f,.083f));
        var coats=new[] { new Color(.33f,.13f,.12f),new Color(.27f,.17f,.29f),new Color(.12f,.21f,.32f) };
        float bodyHeight=Mathf.Max(.86f,lastPlayerVisualSize.y);
        for(int i=0;i<boys.Length;i++)
        {
            boys[i]=friends[BoyRoles[i]];
            boys[i].gameObject.SetActive(true);
            var fabric=StationMaterial(coats[i]);
            for(int arm=0;arm<2;arm++)
            {
                hands[i,arm]=BodyPart(lastStopSet.transform,"Gate grip",Vector3.zero,Vector3.one*.105f,cuffs);
                sleeves[i,arm]=BodyPart(lastStopSet.transform,"Coat sleeve",Vector3.zero,Vector3.one*.1f,fabric);
            }
        }
        float[] cues={.16f,.88f,1.55f,3.36f};
        int nextSound=0;
        for(float time=0;time<3.65f;time+=Time.deltaTime)
        {
            if(nextSound<cues.Length && time>=cues[nextSound]) PlayGateSound(nextSound++);
            float snag=Mathf.Sin(Mathf.Clamp01((time-.14f)/.94f)*Mathf.PI)*8;
            float opening=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-1.24f)/2.18f))*98+snag;
            leftGate.localRotation=Quaternion.Euler(0,opening,0);
            rightGate.localRotation=Quaternion.Euler(0,-opening,0);
            for(int i=0;i<boys.Length;i++)
            {
                Transform leaf=i==0 ? leftGate : rightGate;
                int firstBar=i==1 ? 1 : 4;
                float latch=(i==0 ? 1 : -1)*(FirstGateBar+(firstBar+.5f)*GateBarSpacing);
                Vector3 bar=leaf.TransformPoint(latch,bodyHeight*.56f,-.065f);
                Vector3 away=-forward*(.32f+.055f*Mathf.Sin(time*7+i*.55f))-leaf.forward*.17f;
                Vector3 feet=RouteGround(bar+away);
                boys[i].SetPositionAndRotation(feet,Quaternion.LookRotation(forward));
                var visual=boys[i].GetComponent<SpriteRenderer>();
                if(visual!=null)
                {
                    int step=(Mathf.FloorToInt(opening/19+i*.42f)&1);
                    if(pullSprites[i,step]!=null)
                    {
                        SetGradedSprite(visual,pullSprites[i,step],false);
                        visual.flipX=false;
                    }
                }
                for(int arm=0;arm<2;arm++)
                {
                    float side=arm==0 ? -1 : 1;
                    Vector3 hand=leaf.TransformPoint(latch+side*GateBarSpacing*.5f,bodyHeight*.56f,-.072f);
                    Vector3 shoulder=feet+estateGate.right*(side*.146f)+Vector3.up*(bodyHeight*.59f);
                    Vector3 reach=hand-shoulder;
                    hands[i,arm].position=hand;
                    sleeves[i,arm].SetPositionAndRotation((hand+shoulder)*.5f,Quaternion.FromToRotation(Vector3.up,reach));
                    sleeves[i,arm].localScale=new Vector3(.115f,reach.magnitude+.075f,.117f);
                }
            }
            yield return null;
        }
        leftGate.localRotation=Quaternion.Euler(0,98,0);
        rightGate.localRotation=Quaternion.Euler(0,-98,0);
        foreach(var grip in hands) Destroy(grip.gameObject);
        foreach(var sleeve in sleeves) Destroy(sleeve.gameObject);
        gatePullActive=false;
        Physics.SyncTransforms();
    }

    Sprite[,] CreateGatePullSprites()
    {
        var poses=new Sprite[3,2];
        var sheet=Resources.Load<Texture2D>("Characters/WinterBoysGatePull");
        if(sheet==null || !sheet.isReadable)
        {
            for(int role=0;role<3;role++)
                if(directionalSprites.TryGetValue(friends[BoyRoles[role]],out var existing))
                    poses[role,0]=poses[role,1]=existing[1];
            return poses;
        }
        var pixels=sheet.GetPixels32();
        for(int role=0;role<3;role++)
        for(int step=0;step<2;step++)
        {
            if(!directionalSprites.TryGetValue(friends[BoyRoles[role]],out var original)) continue;
            int column=role==0 ? 0 : role==1 ? 2 : 1;
            int row=1-step;
            int x0=column*sheet.width/3, x1=(column+1)*sheet.width/3;
            int y0=row*sheet.height/2, y1=(row+1)*sheet.height/2;
            int minX=x1,minY=y1,maxX=x0,maxY=y0;
            for(int y=y0;y<y1;y++)
            for(int x=x0;x<x1;x++)
            {
                if(pixels[y*sheet.width+x].a<50) continue;
                minX=Mathf.Min(minX,x); minY=Mathf.Min(minY,y);
                maxX=Mathf.Max(maxX,x); maxY=Mathf.Max(maxY,y);
            }
            if(maxX<=minX || maxY<=minY) continue;
            int height=maxY-minY+1;
            poses[role,step]=Sprite.Create(sheet,new Rect(minX,minY,maxX-minX+1,height),
                new Vector2(.5f,0),height/(original[0].bounds.size.y*.92f),0,SpriteMeshType.FullRect);
            Sprite reference=role==1 && actors[role].bodySprite==null && original[3]!=null ? original[3] : original[0];
            RegisterPoseGrade(poses[role,step],reference,CoatHues[role]);
            winterSprites.Add(poses[role,step]);
        }
        return poses;
    }
}
