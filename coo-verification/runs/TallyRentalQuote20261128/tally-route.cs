var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var at=zone.GetEntityCell(actor);
var owner=zone.GetReadOnlyEntities().Single(e=>e.ID=="22533" && e.BlueprintName=="Quartermaster");
var dest=zone.GetEntityCell(owner);
var first=(at.X,at.Y);
var queue=new Queue<(int x,int y)>();
var parent=new Dictionary<(int x,int y),(int x,int y)>();
queue.Enqueue(first);
parent.Add(first,first);
var steps=new List<int[]>();
int[] delta={-1,0,1};
bool usable=false;
while(queue.Count>0 && parent.Count<1200)
{
    var next=queue.Dequeue();
    if (Math.Max(Math.Abs(next.x-dest.X), Math.Abs(next.y-dest.Y))==1)
    {
        usable=true;
        for (var cell=next; !cell.Equals(first); cell=parent[cell])
        {
            var prior=parent[cell];
            steps.Add(new[]{cell.x-prior.x,cell.y-prior.y});
        }
        steps.Reverse();
        break;
    }
    foreach(int dx in delta) foreach(int dy in delta)
    {
        var position=(next.x+dx,next.y+dy);
        var cell=zone.GetCell(position.Item1, position.Item2);
        if (cell==null || cell.BlocksMovement(actor) || parent.ContainsKey(position)) continue;
        parent.Add(position,next);
        queue.Enqueue(position);
    }
}
return new { x=at.X,y=at.Y,merchantX=dest.X,merchantY=dest.Y,id=owner.ID,distance=Math.Max(Math.Abs(at.X-dest.X),Math.Abs(at.Y-dest.Y)), Usable=usable, steps };
