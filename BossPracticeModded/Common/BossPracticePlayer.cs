using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

public class BossPracticePlayer : ModPlayer
{
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Main.dedServ)
            return;
        if (BossPracticeModded.OpenMenuKeybind?.JustPressed == true)
            BossPracticeUiSystem.Instance.Toggle();
    }
}
