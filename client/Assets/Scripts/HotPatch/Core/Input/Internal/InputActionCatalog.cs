using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal static class InputActionCatalog
    {
        private static readonly InputActionCatalogEntry[] Entries =
        {
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Move", InputActionId.Move),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Look", InputActionId.Look),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Attack", InputActionId.Attack),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "HeavyAttack", InputActionId.HeavyAttack),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Dodge", InputActionId.Dodge),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Block", InputActionId.Block),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Skill1", InputActionId.Skill1),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Skill2", InputActionId.Skill2),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Skill3", InputActionId.Skill3),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Skill4", InputActionId.Skill4),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Interact", InputActionId.Interact),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "LockTarget", InputActionId.LockTarget),
            new InputActionCatalogEntry(InputContextId.Gameplay, InputBindingNames.MapGameplay, "Pause", InputActionId.Pause),

            new InputActionCatalogEntry(InputContextId.UI, InputBindingNames.MapUI, "Navigate", InputActionId.Navigate),
            new InputActionCatalogEntry(InputContextId.UI, InputBindingNames.MapUI, "Submit", InputActionId.Submit),
            new InputActionCatalogEntry(InputContextId.UI, InputBindingNames.MapUI, "Cancel", InputActionId.Cancel),
            new InputActionCatalogEntry(InputContextId.UI, InputBindingNames.MapUI, "Point", InputActionId.Point),
            new InputActionCatalogEntry(InputContextId.UI, InputBindingNames.MapUI, "Click", InputActionId.Click),

            new InputActionCatalogEntry(InputContextId.Dialog, InputBindingNames.MapDialog, "Submit", InputActionId.DialogSubmit),
            new InputActionCatalogEntry(InputContextId.Dialog, InputBindingNames.MapDialog, "Cancel", InputActionId.DialogCancel),
            new InputActionCatalogEntry(InputContextId.Dialog, InputBindingNames.MapDialog, "Skip", InputActionId.DialogSkip),

            new InputActionCatalogEntry(InputContextId.Cutscene, InputBindingNames.MapCutscene, "Skip", InputActionId.CutsceneSkip),

            new InputActionCatalogEntry(InputContextId.Debug, InputBindingNames.MapDebug, "ToggleDebugger", InputActionId.ToggleDebugger),
        };

        public static IReadOnlyList<InputActionCatalogEntry> AllEntries => Entries;

        public static InputBlockMask GetBlockMask(InputActionId actionId)
        {
            switch (actionId)
            {
                case InputActionId.Move:
                case InputActionId.Look:
                case InputActionId.Attack:
                case InputActionId.HeavyAttack:
                case InputActionId.Dodge:
                case InputActionId.Block:
                case InputActionId.Skill1:
                case InputActionId.Skill2:
                case InputActionId.Skill3:
                case InputActionId.Skill4:
                case InputActionId.Interact:
                case InputActionId.LockTarget:
                case InputActionId.Pause:
                    return InputBlockMask.Gameplay;

                case InputActionId.Navigate:
                case InputActionId.Submit:
                case InputActionId.Cancel:
                case InputActionId.Point:
                case InputActionId.Click:
                    return InputBlockMask.UI;

                case InputActionId.DialogSubmit:
                case InputActionId.DialogCancel:
                case InputActionId.DialogSkip:
                case InputActionId.CutsceneSkip:
                case InputActionId.ToggleDebugger:
                    return InputBlockMask.None;

                default:
                    return InputBlockMask.None;
            }
        }

        public static string GetMapName(InputContextId contextId)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                InputActionCatalogEntry entry = Entries[i];
                if (entry.Context == contextId)
                    return entry.MapName;
            }

            GameLogger.LogError($"InputActionCatalog.GetMapName failed, unknown context. Context={contextId}");
            return string.Empty;
        }
    }
}
