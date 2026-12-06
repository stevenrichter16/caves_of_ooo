using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Saved identity and bell awareness on a normal living actor.</summary>
    public sealed class MorrowfastResidentPart : Part
    {
        public override string Name => "MorrowfastResident";
        internal const string AskBellAction = "AskMorrowfastHeardBell";
        public string ResidentId = "";
        public int LastBellTurn = -1;
        public string LastBellMode = "";
        public override void OnAfterLoad(SaveReader reader) { MorrowfastContent.EnsureRegistered(); }
        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "MorrowfastBellRung")
            {
                LastBellTurn = TurnManager.Active?.TickCount ?? 0;
                LastBellMode = e.GetStringParameter("Mode", "");
            }
            return true;
        }

        private static MorrowfastResidentPart HeardBellAtGreeting(Entity speaker, Entity listener)
        {
            var memory = speaker?.GetPart<MorrowfastResidentPart>();
            if (memory == null || memory.LastBellTurn < 0 || ConversationManager.CurrentNode?.ID != "Start"
                || ConversationManager.Speaker != speaker || ConversationManager.Listener != listener
                || !MorrowfastQuests.ResidentPresent(speaker, listener, out var resident)
                || ConversationManager.CurrentConversation?.ID != MorrowfastContent.ResidentConversationId(resident)) return null;
            return memory;
        }

        internal static void AddBellQuestion(List<ChoiceData> choices)
        {
            if (HeardBellAtGreeting(ConversationManager.Speaker, ConversationManager.Listener) == null) return;
            // Keep the authored topics on their usual letters, with the question just before Leave.
            int leave = choices.FindIndex(choice => choice.Target == "End" && (choice.Actions?.Count ?? 0) == 0);
            choices.Insert(leave < 0 ? choices.Count : leave, new ChoiceData
            {
                Text = "How did the watch bell sound the last time you heard it?",
                Actions = new List<ConversationParam> { new ConversationParam { Key = AskBellAction, Value = "" } }
            });
        }

        internal static string AskAboutBell(Entity speaker, Entity listener, string unused)
        {
            var memory = HeardBellAtGreeting(speaker, listener);
            if (memory == null) return "bell_recollection_unavailable";
            var reply = new NodeData { ID = "HeardWatchBell", Text = memory.DescribeLastBell() };
            reply.Choices.Add(new ChoiceData { Text = "Back.", Target = "Start" });
            reply.Choices.Add(new ChoiceData { Text = "Leave.", Target = "End" });
            ConversationManager.CurrentNode = reply;
            return null;
        }

        private string DescribeLastBell()
        {
            if (LastBellMode == "quiet")
            {
                if (ResidentId == "north-guard-east") return "'A soft tap. I heard it well enough to look up from my slate.'";
                if (ResidentId == "north-guard-west") return "'A low note. I could still hear the frogs underneath it. That's enough bell for my ears.'";
            }
            if (LastBellMode == "loud")
            {
                switch (ResidentId)
                {
                    case "north-guard-east": return "'A clear, ringing note. It made me look up from my slate.'";
                    case "north-guard-west": return "'A sharp clang. I had to wait for it to die away before I could hear the frogs again.'";
                    case "east-robed-resident": return "'I heard a clear ring from the arch. You can put my name beside that much.'";
                    case "western-shopkeeper": return "'A clear clang. I was listening for footsteps, and for a moment all I heard was the bell.'";
                    case "southwest-craftsperson": return "'A hard, clear ring. Reminded me of a hook striking stone.'";
                    case "southern-food-vendor": return "'A bright clang. Rang in my ears like two pot lids knocked together.'";
                    case "farra-sprig": return "'A clear ring. I lifted my head the way I do when somebody calls me to supper.'";
                    case "edden-brack": return "'A sharp ring. Made me look up. That's all I have to tell.'";
                }
            }
            // Older saves record that the resident heard a call, without recording its sound.
            return "'I remember hearing the watch bell. I couldn't tell you how it sounded.'";
        }
    }
}
