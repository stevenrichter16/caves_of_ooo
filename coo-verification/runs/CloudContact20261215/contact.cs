        // Old clouds predate the Examine action. Keep any authored reader intact.
        public override void OnAfterLoad(SaveReader reader)
        {
            if (ParentEntity?.HasTag("Gas") == true && !ParentEntity.HasPart<ExaminablePart>())
                ParentEntity.AddPart(new ExaminablePart());
        }

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 10;

        private bool Disclosed(DescribeContext context)
            => Density > 0 && context?.Viewer != null && context.Owner == ParentEntity
                && WorldResourceActions.Ground(context.Viewer, context.Zone)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, context.Zone, context.Cell)
                && ParentEntity.GetPart<GasPoolPart>() == this;

        private string Concentration => $"Density {Density}" + (Stable ? " (persistent)" : "");

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
        {
            if (Disclosed(context)) lines.Add(Concentration);
        }

        public string DescribeState(DescribeContext context)
        {
            if (!Disclosed(context)) return null;
            // Read actual behavior, including modified clouds. Never simulate exposure
            // or promise how quickly a cloud that can spread or merge will clear.
            var lines = new List<string> { Concentration };
            foreach (var part in ParentEntity.Parts)
            {
                if (part.ParentEntity != ParentEntity) continue;
                string risk = part switch
                {
                    GasPoisonPart _ => "Even a thin cloud can poison you.",
                    GasSleepPart _ => "Breathing this can put you to sleep.",
                    GasConfusionPart _ => "Breathing this can confuse you.",
                    GasStunPart _ => "This gas can stun you.",
                    GasCryoPart _ => "This mist can freeze you.",
                    GasFungalSporesPart _ => "These spores can cause a fungal infection.",
                    GasBloomSporesPart _ => "These spores can spread the Driving Bloom.",
                    GasPlasmaPart _ => "Plasma can lower your resistance to heat, cold and electricity.",
                    _ => null
                };
                if (risk != null && !lines.Contains(risk)) lines.Add(risk);
            }
            return string.Join("\n", lines);
        }

