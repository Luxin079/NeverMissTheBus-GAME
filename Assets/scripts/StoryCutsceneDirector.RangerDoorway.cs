using System.Collections.Generic;
using UnityEngine;

public partial class StoryCutsceneDirector
{
    void AddCabinBackDoor(Transform station)
    {
        var art=station.Find("Cozy Mountain Cabin");
        var walls=art!=null ? art.Find("CabinWalls") : null;
        if(walls==null || rangerDoor==null)
        {
            backDoor=station.Find("Back door");
            if(backDoor!=null) rearClosed=backDoor.localRotation;
            return;
        }
        var filter=walls.GetComponent<MeshFilter>();
        if(filter==null || filter.sharedMesh==null || !filter.sharedMesh.isReadable)
        {
            Debug.LogError("The ranger cabin wall mesh must have Read/Write enabled for the rear doorway.",walls);
            return;
        }
        const float halfWidth=.57f;
        const float top=2.24f;
        cabinDoorwayMesh=CutBackDoorway(filter.sharedMesh,halfWidth,top-walls.localPosition.y);
        filter.sharedMesh=cabinDoorwayMesh;
        walls.GetComponent<MeshCollider>().sharedMesh=cabinDoorwayMesh;
        foreach(var wall in art.GetComponents<BoxCollider>())
        {
            if(wall.center.z>=-3.45f) continue;
            var size=wall.size;
            float width=(size.x-halfWidth*2)*.5f;
            for(int side=-1;side<=1;side+=2)
            {
                var jamb=art.gameObject.AddComponent<BoxCollider>();
                jamb.size=new Vector3(width,size.y,size.z);
                jamb.center=wall.center+Vector3.right*(side*(width*.5f+halfWidth));
            }
            var header=art.gameObject.AddComponent<BoxCollider>();
            float upper=wall.center.y+size.y*.5f;
            header.center=new Vector3(0,(upper+top)*.5f,wall.center.z);
            header.size=new Vector3(halfWidth*2,upper-top,size.z);
            wall.enabled=false;
        }
        var duplicate=Instantiate(rangerDoor,station,false);
        duplicate.name="Back door";
        backDoor=duplicate.transform;
        backDoor.SetLocalPositionAndRotation(new Vector3(.966f+halfWidth,.13f,7.38f),Quaternion.identity);
        rearClosed=backDoor.localRotation;
        var porch=StationPart(station,"Back step",new Vector3(.966f,.017f,7.78f),
            new Vector3(1.48f,.14f,.74f),winterPalette.stationTimber);
        if(porch!=null) porch.gameObject.layer=LayerMask.NameToLayer("ground");
    }

    struct WallVertex
    {
        public Vector3 position,normal;
        public Vector2 uv;
        public static WallVertex Lerp(WallVertex a,WallVertex b,float t) => new WallVertex {
            position=Vector3.Lerp(a.position,b.position,t),
            normal=Vector3.Lerp(a.normal,b.normal,t).normalized,
            uv=Vector2.Lerp(a.uv,b.uv,t)
        };
    }

    static Mesh CutBackDoorway(Mesh source,float halfWidth,float doorwayTop)
    {
        // Each plane keeps the part outside the opening and passes the rest to
        // the next plane. The final fragment inside all four planes is removed.
        var planes=new[] {
            new Plane(Vector3.back,new Vector3(0,0,-3.42f)),
            new Plane(Vector3.right,new Vector3(-halfWidth,0,0)),
            new Plane(Vector3.left,new Vector3(halfWidth,0,0)),
            new Plane(Vector3.down,new Vector3(0,doorwayTop,0))
        };
        var sourcePositions=source.vertices;
        var sourceNormals=source.normals;
        var sourceUvs=source.uv;
        var positions=new List<Vector3>();
        var normals=new List<Vector3>();
        var uvs=new List<Vector2>();
        var mesh=new Mesh {name="Cabin walls with rear doorway",subMeshCount=source.subMeshCount};
        var trianglesByMaterial=new List<int>[source.subMeshCount];
        for(int material=0;material<source.subMeshCount;material++)
        {
            var triangles=source.GetTriangles(material);
            var output=new List<int>();
            trianglesByMaterial[material]=output;
            for(int triangle=0;triangle<triangles.Length;triangle+=3)
            {
                var remaining=new List<WallVertex>(3);
                for(int j=0;j<3;j++)
                {
                    int index=triangles[triangle+j];
                    remaining.Add(new WallVertex {position=sourcePositions[index],normal=sourceNormals[index],uv=sourceUvs[index]});
                }
                foreach(var plane in planes)
                {
                    if(remaining.Count<3) break;
                    var outside=ClipWall(remaining,plane,false);
                    int start=positions.Count;
                    foreach(var vertex in outside)
                    {
                        positions.Add(vertex.position); normals.Add(vertex.normal); uvs.Add(vertex.uv);
                    }
                    for(int j=1;j<outside.Count-1;j++)
                    {
                        output.Add(start); output.Add(start+j); output.Add(start+j+1);
                    }
                    remaining=ClipWall(remaining,plane,true);
                }
            }
        }
        if(positions.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(positions);
        mesh.SetNormals(normals);
        mesh.SetUVs(0,uvs);
        mesh.subMeshCount=source.subMeshCount;
        for(int i=0;i<source.subMeshCount;i++) mesh.SetTriangles(trianglesByMaterial[i],i);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    static List<WallVertex> ClipWall(List<WallVertex> polygon,Plane plane,bool inside)
    {
        var result=new List<WallVertex>(polygon.Count+1);
        var a=polygon[polygon.Count-1];
        float aDistance=plane.GetDistanceToPoint(a.position);
        foreach(var b in polygon)
        {
            float bDistance=plane.GetDistanceToPoint(b.position);
            bool keepA=(aDistance>=0)==inside;
            bool keepB=(bDistance>=0)==inside;
            if(keepA!=keepB) result.Add(WallVertex.Lerp(a,b,aDistance/(aDistance-bDistance)));
            if(keepB) result.Add(b);
            a=b;
            aDistance=bDistance;
        }
        return result;
    }
}
