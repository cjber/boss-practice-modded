using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

public class BossPracticePlayer : ModPlayer
{
    private bool boundDefaults;

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Main.dedServ)
            return;
        if (!boundDefaults)
        {
            boundDefaults = true;
            BossPracticeModded.EnsureKeybindDefaults();
        }
        if (BossPracticeModded.OpenMenuKeybind?.JustPressed == true)
            BossPracticeUiSystem.Instance.Toggle();
    }
}
