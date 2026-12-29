from pathlib import Path
_,box,mp,ms,pick,world,req=map(Path,(Path(__file__).parent/'owned').read_text().splitlines())
def edit(s,a,b):
 assert a in s,a
 return s.replace(a,b)
s=box.read_text()
i=s.index('        bool ListedOnce')
s=s[:i]+'''        internal string Bearing => actorCell == boxCell ? "here"
            : SoundingRodPart.Bearing(boxCell.X - actorCell.X, boxCell.Y - actorCell.Y);
        internal string PlaceName => $"{DisplayName} ({Bearing})";

        // Only player-held storage within the same working reach. No authority
        // over the receiver's contents is needed or granted by this delivery.
        internal bool CanReceiveFrom(MaterialProcessStock source)
            => actor == source.actor && zone == source.zone && Box != source.Box && boxCell != source.boxCell
                && ToolBoxAccessible() && Container.OffersStorageView && Container.InStorageReach(actor, zone, boxCell)
                && !Box.HasTag("Creature") && !Box.HasPart<BrainPart>()
                && !Box.HasPart<DeliveryStoragePart>() && !Box.HasPart<PublicCargoStoragePart>()
                && !boxCell.Objects.Any(other => other != Box && other.BlueprintName == "CampBox"
                    && WorldResourceActions.DisclosedGroundOccupant(other, zone, boxCell));

        internal IEnumerable<MaterialProcessStock> OtherToolBoxes()
        {
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<ContainerPart>())
                if (box != Box && box.BlueprintName == "CampBox" && !MaterialProcessService.IsProtected(box)
                    && WorldResourceActions.Nearby(actor, box, zone)
                    && Resolve(actor, box, zone) is { } other && other.CanReceiveFrom(this))
                    yield return other;
        }

'''+s[i:]
s=edit(s,'Func<bool, string> register','Func<bool, MaterialProcessStock, string> register')
i=s.index('            string supplies =');j=s.index('        // A recipe opened',i)
s=s[:i]+'''            var neighbors = plan.Stock.OtherToolBoxes().OrderBy(o => o.Bearing, StringComparer.Ordinal).ToArray();
            bool multiple = neighbors.Length != 0;
            string source = multiple ? plan.Stock.PlaceName : plan.StockName;
            string supplies = $"One turn. Use {ingredients} from the {source}. ";
            var choices = new InventoryActionList();
            InventoryAction Option(bool store, MaterialProcessStock other = null)
            {
                int weight = plan.StoredToolWeight;
                string receiver = other?.PlaceName ?? source;
                if (!plan.RoomForTool(store, other))
                {
                    string reason = multiple
                        ? store ? $"Free one slot in the {receiver} or choose another destination."
                            : $"Free {weight} lb in your pack or choose a box."
                        : !plan.RoomForTool(!store) ? $"Free {weight} lb in your pack or one slot in the {plan.StockName}."
                        : store ? $"Make one free slot in the {plan.StockName} or choose Pack."
                            : $"The tool weighs {weight} lb. Free space in your pack or choose Camp box.";
                    return choices.AddDisabled("box-work", name, store ? "box-tool-full" : "tool-pack-full", reason, '\\0', 19);
                }
                var token = register(store, other);
                if (token == null) return null;
                string destination = store ? $"Leave the finished tool in the {receiver}."
                    : $"Put the tool in your pack (+{weight} lb).";
                return choices.AddActionWithHint("box-work", name, Prefix + token,
                    supplies + destination, '\\0', 19, false, ActionTime.OneAction);
            }
            var options = new List<(string Label, InventoryAction Action)>
            {
                ("Pack", Option(false)),
                (multiple ? "Box " + plan.Stock.Bearing : "Camp box", Option(true))
            };
            if (options.Any(o => o.Action == null)) return null;
            foreach (var other in neighbors)
                if (Option(true, other) is { } action) options.Add(("Box " + other.Bearing, action));
            // Prefer pack, then the supply box. Expose the first usable choice
            // in both menus even when neither of those has room.
            var ordered = options.OrderBy(o => o.Action.IsDisabled).ToArray();
            return ordered[0].Action.WithWorldMenuOptions(name, ordered);
        }

'''+s[j:]
s=edit(s,'ToolChoice(plan, store =>','ToolChoice(plan, (store, other) =>')
s=edit(s,'TryQuote(plan, storeTool: store);','TryQuote(plan, storeTool: store, otherBox: other);')
s=edit(s,'Token(plan, false, store))','Token(plan, false, store, other))')
s=edit(s,'string Token(MaterialProcessPlan plan, bool keepGrit, bool storeTool)','string Token(MaterialProcessPlan plan, bool keepGrit, bool storeTool, MaterialProcessStock other = null)')
s=edit(s,'p.Value.StoreTool == storeTool','p.Value.StoreTool == storeTool && p.Value.OtherBox?.Box == other?.Box')
s=edit(s,'storeTool: storeTool);','storeTool: storeTool, otherBox: other);')
box.write_text(s)
s=edit(mp.read_text(),'internal bool RoomForTool(bool inBox)\n        {','''internal bool RoomForTool(bool inBox, MaterialProcessStock other = null)
        {
            // Only the input box can count slots vacated by this payment.
            if (other != null)
                return inBox && Stock != null && other.CanReceiveFrom(Stock)
                    && (other.Container.MaxItems < 0 || other.Container.Contents.Count < other.Container.MaxItems);''')
mp.write_text(s)
s=ms.read_text()
s=edit(s,'internal readonly bool StoreTool;','''internal readonly bool StoreTool;
            internal readonly MaterialProcessStock OtherBox;
            readonly string otherName;
            internal MaterialProcessStock Receiver => OtherBox ?? Plan.Stock;
            internal bool ReceiverCurrent() => OtherBox == null
                || Plan.RoomForTool(StoreTool, OtherBox) && OtherBox.PlaceName == otherName;''')
s=edit(s,'bool keepGritInStock, bool storeTool)','bool keepGritInStock, bool storeTool, MaterialProcessStock otherBox)')
s=edit(s,'StoreTool=storeTool;','StoreTool=storeTool;\n                OtherBox=otherBox;otherName=otherBox?.PlaceName;')
s=edit(s,'|| Plan.RoomForTool(StoreTool))','|| (OtherBox == null ? Plan.RoomForTool(StoreTool) : ReceiverCurrent()))')
s=edit(s,'bool storeTool = false)','bool storeTool = false, MaterialProcessStock otherBox = null)')
s=edit(s,'gritGround, keepGritInStock, storeTool);','gritGround, keepGritInStock, storeTool, otherBox);')
s=edit(s,'|| storeTool && plan.StoredToolWeight < 0','|| otherBox != null && (!storeTool || IsProtected(otherBox.Box))\n                || storeTool && plan.StoredToolWeight < 0')
s=edit(s,'!plan.RoomForTool(storeTool)','!plan.RoomForTool(storeTool, otherBox)')
s=edit(s,'            if(!tx.TryClaimAction(actor)', '''            if (quote.OtherBox is { } receiver)
            {
                if (!tx.TryClaim(receiver.Box, actor, command) || !Guard(receiver.Box, tx)) return Refuse();
                participants = participants.Append(receiver.Box).ToArray();
            }
            if(!tx.TryClaimAction(actor)''')
s=edit(s,'|| plan.ToolStockAccessible(tx);','|| plan.ToolStockAccessible(tx) && quote.ReceiverCurrent();')
s=edit(s,'!plan.Stock.Available(storedTool, tx)','!quote.Receiver.Available(storedTool, tx)')
s=edit(s,'var box = plan.Stock.Container;', 'var box = quote.Receiver.Container;')
s=edit(s,'!plan.Stock.Contains(storedTool)','!quote.Receiver.Contains(storedTool)')
s=edit(s,'message = $"You leave {output} in the {plan.StockName}.";','message = $"You leave {output} in the {quote.OtherBox?.PlaceName ?? plan.StockName}.";')
ms.write_text(s)
s=edit(req.read_text(),'|| MaterialProcessService.TryQuote(plan) != null);','''|| MaterialProcessService.TryQuote(plan) != null
                            || stock.OtherToolBoxes().Any(receiver =>
                                MaterialProcessService.TryQuote(plan, storeTool: true, otherBox: receiver) != null));''')
req.write_text(s)
