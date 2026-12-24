// Disposable product only. Never send these measurements to either player role.
public sealed partial class SimulatorDriver
{
    string issuedState;

    string GuardState(Receipt r)
    {
        // The native background guard owns OS focus. Unity's logical focus
        // remains true on some off-focus standalone builds.
        if (!r.stable || r.pending || r.fx || !r.turn ||
            AudioListener.volume != 0 || !AudioListener.pause)
            throw new Exception("Unsettled presentation");
        var state = new Evidence();
        if (input.CurrentZone != null && input.PlayerEntity != null)
            MeasurePanel(state);
        var dialogue = Panel();
        if (dialogue != null) dialogue.at = 0;
        // Ignore animation clocks. Do not ignore a different choice, a reveal
        // changing key meaning, a different turn, position, item or resource.
        return Fingerprint(string.Join("|",r.tick,r.ui,r.game,r.zone,r.x,r.y,r.slot,r.hp,r.drams,
            string.Join(",",r.inventory??Array.Empty<string>()),JsonUtility.ToJson(state),
            dialogue == null ? "-" : JsonUtility.ToJson(dialogue)));
    }

    bool prepared, measuring;
    Entity primary, other, decoy;

    void ArrangeStudy(Setup setup)
    {
        measuring = true;
        prepared = false;
        var z = input.CurrentZone;
        var p = input.PlayerEntity;
        var (x,y) = z.GetEntityPosition(p);
        if (setup.kind == "supplies")
        {
            // Fixed placement rule, never try a second seed or alter terrain.
            var points = from j in Enumerable.Range(3, Zone.Height-6)
                         from i in Enumerable.Range(13, Zone.Width-18)
                         orderby Math.Abs(x-i)+Math.Abs(y-j), j, i
                         select (i,j);
            foreach (var (u,v) in points)
            {
                bool Clear(int a,int b) => z.InBounds(a,b) && z.CanPlaceFootprint(p,a,b,ignoring:p)
                    && !z.GetCell(a,b).Objects.Any(o=>o!=p && (o.HasPart<BrainPart>() || o.HasTag("Solid")));
                if (!Enumerable.Range(-12,16).All(d => Clear(u+d,v)) ||
                    !Clear(u+3,v+1) || !Clear(u+3,v+2) || !Clear(u-12,v-1) ||
                    !Clear(u-9,v+1)) continue;
                if ((u,v)!=(x,y) && !z.MoveEntity(p,u,v)) return;
                var bag = p.GetPart<InventoryPart>();
                for (int i=0;i<3;i++)
                    if (!bag.AddObject(input.EntityFactory.CreateEntity("FrostTonic"))) return;
                prepared=true;
                return;
            }
            return;
        }
        Entity Spawn(string name, int a, int b)
        {
            var e = input.EntityFactory.CreateEntity(name);
            return e!=null && z.InBounds(a,b) && z.CanPlaceFootprint(e,a,b) && z.AddEntity(e,a,b) ? e : null;
        }
        if (setup.kind=="encounter" && setup.argument>=1 && setup.argument<=2)
        {
            primary=Spawn("MarlbackScrabbler",x+3,y);
            other=Spawn("MarlbackScrabbler",x+3,y+setup.argument);
            prepared=primary!=null && other!=null;
        }
        else if (setup.kind=="later" && setup.argument>=0 && setup.argument<=2)
        {
            // A different pair west of the player. The unrelated setting has no pair.
            primary=other=null;
            if (setup.argument!=2)
            {
                primary=Spawn("MarlbackScrabbler",x-3,y);
                other=Spawn("MarlbackScrabbler",x-3,y-1);
                if (primary==null || other==null) return;
            }
            if (setup.argument!=1)
            {
                decoy=Spawn("DriedMeat",x,y+1);
                if (decoy==null) return;
            }
            prepared=true;
        }
    }

    void MeasureStudy(Evidence data)
    {
        if (!measuring) return;
        var p=input.PlayerEntity;
        var pack=p.GetPart<InventoryPart>().Objects.Where(e=>e.BlueprintName=="FrostTonic").ToArray();
        var item=pack.FirstOrDefault();
        var lines=new System.Collections.Generic.List<string>();
        lines.Add("ready|"+prepared);
        lines.Add("count|"+pack.Sum(e=>e.GetPart<StackerPart>()?.StackCount??1));
        lines.Add("range|"+(item==null ? 0 : HandlingService.GetThrowRange(p,item)));
        foreach (var e in new [] {primary,other,decoy})
        {
            var cell=e==null?null:input.CurrentZone.GetEntityCell(e);
            if (cell!=null) lines.Add($"unit|{e.BlueprintName}|{cell.X}|{cell.Y}|{cell.IsVisible}|"+
                (e.GetPart<StatusEffectsPart>()?.HasEffect<FrozenEffect>()==true));
        }
        var ui=input.InventoryUI;
        if (ui && ui.IsOpen && !frozen)
        {
            var context=ui.GetType().GetMethod("CurrentActionContext",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(ui,null);
            if (context is Entity selected) lines.Add("pick|"+selected.BlueprintName);
            var popup=Field(ui,"_itemActionPopup");
            if (popup!=null)
            {
                var source=(Entity)popup.GetType().GetField("Item").GetValue(popup);
                lines.Add("menu|"+source.BlueprintName);
                var actions=(IEnumerable)popup.GetType().GetField("Actions").GetValue(popup);
                int index=0;
                foreach (object a in actions)
                {
                    var command=(string)a.GetType().GetField("Command").GetValue(a);
                    if (command=="throw" && index<26) lines.Add("shortcut|"+(char)('A'+index));
                    index++;
                }
            }
        }
        data.transfer=lines.ToArray();
    }
}
