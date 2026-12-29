from pathlib import Path
def rep(path,b,a):
 p=Path(path); s=p.read_text(); assert s.count(b)==1,(path,b); p.write_text(s.replace(b,a))
g='Assets/Scripts/Gameplay/'
rep('Assets/Scripts/Data/Conversations/ConversationData.cs','        public bool AllowEscape', '''        // Facts disclosed by this line when the listener actually reaches it.
        public List<string> Reveals;
        public bool AllowEscape''')
p=g+'Conversations/ConversationManager.cs'
rep(p,'            CurrentNode = startNode;\n','')
rep(p,'            RefreshVisibleChoices();\n            return true;\n        }\n\n        /// <summary>\n        /// Select','            EnterNode(startNode);\n            return true;\n        }\n\n        /// <summary>\n        /// Select')
rep(p,'            CurrentNode = targetNode;\n            RefreshVisibleChoices();\n            return true;', '''            EnterNode(targetNode);
            return true;
        }

        private static void EnterNode(NodeData node)
        {
            CurrentNode = node;
            if (node.Reveals != null)
                foreach (string topic in node.Reveals)
                    KnowledgePart.Teach(Listener, topic, 3);
            RefreshVisibleChoices();''')
p=g+'NarrativeState/KnowledgePart.cs'
rep(p,'Per-NPC knowledge store.', 'Per-character knowledge store.')
rep(p,'        public void Reveal(string topic, int tier)', '''        public static void Teach(Entity learner, string topic, int tier)
        {
            if (learner == null || string.IsNullOrWhiteSpace(topic) || tier <= 0) return;
            var knowledge = learner.GetPart<KnowledgePart>();
            if (knowledge == null)
            {
                knowledge = new KnowledgePart();
                learner.AddPart(knowledge);
            }
            knowledge.Reveal(topic, tier);
        }

        public void Reveal(string topic, int tier)''')
p=g+'Conversations/ConversationPredicates.cs'
s=Path(p).read_text(); start=s.index('            Register("IfSpeakerKnows"'); end=s.index('            });',start)+15
rep(p,s[start:end],'''            Register("IfSpeakerKnows", (speaker, listener, arg) => KnowsTopic(speaker, arg));
            Register("IfListenerKnows", (speaker, listener, arg) => KnowsTopic(listener, arg));''')
rep(p,'        private static void RegisterDefaults()', '''        private static bool KnowsTopic(Entity character, string argument)
        {
            int colon = argument?.LastIndexOf(':') ?? -1;
            return colon > 0 && int.TryParse(argument.Substring(colon + 1), out int tier)
                && tier > 0 && character?.GetPart<KnowledgePart>()?.Knows(argument.Substring(0, colon), tier) == true;
        }

        private static void RegisterDefaults()''')
p=g+'Conversations/ConversationActions.cs'
rep(p,'''                Entity target = parts[0] == "Speaker" ? speaker : listener;
                var kp = target?.GetPart<KnowledgePart>();
                kp?.Reveal(parts[1], tier);''','''                if (parts[0] == "Speaker") KnowledgePart.Teach(speaker, parts[1], tier);
                else if (parts[0] == "Listener") KnowledgePart.Teach(listener, parts[1], tier);''')
p='Assets/Tests/EditMode/Gameplay/Alchemy/BrewingServiceTests.cs'
rep(p,'BlueprintName = "TestBrewFlask"','BlueprintName = "TonicFlask"')
rep(p,'      ""Name"": ""BrewedTonic"",','''      ""Name"": ""TonicFlask"",
      ""Inherits"": ""Item"",
      ""Parts"": [{ ""Name"": ""LiquidVessel"" }]
    },
    {
      ""Name"": ""BrewedTonic"",''')
p=g+'Farming/CropPart.cs'; comment='        /// <summary>Read-only visible-world description. A detached, hidden or\n        /// foreign crop cannot advertise live growth through a stale reader.</summary>\n'
rep(p,comment,''); rep(p,'        internal string DescribeGrowth(',comment+'        internal string DescribeGrowth(')
