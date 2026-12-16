using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;
using BossPracticeModded.Common;

namespace BossPracticeModded;

public class BossPracticeModded : Mod
{
    public static BossPracticeModded? Instance { get; private set; }
    public static ModKeybind? OpenMenuKeybind { get; private set; }

    public override void Load()
    {
        Instance = this;
        if (!Main.dedServ)
        {
            OpenMenuKeybind = KeybindLoader.RegisterKeybind(this, "OpenMenu", Keys.P);
        }
    }

    // tModLoader leaves keys added by a newly enabled mod empty in existing input profiles until
    // the player resets mod keybinds in Controls; fill the default only while it is still empty.
    public static void EnsureKeybindDefaults()
    {
        PlayerInputProfile? profile = PlayerInput.CurrentProfile;
        if (profile == null)
            return;
        string fullName = Instance?.Name + "/OpenMenu";
        string defaultBinding = Keys.P.ToString();
        foreach (InputMode mode in new[] { InputMode.Keyboard, InputMode.KeyboardUI })
        {
            Dictionary<string, List<string>> status = profile.InputModes[mode].KeyStatus;
            if (!status.TryGetValue(fullName, out List<string>? keys))
            {
                keys = new List<string>();
                status[fullName] = keys;
            }
            if (keys.Count == 0)
                keys.Add(defaultBinding);
        }
    }

    public override void Unload()
    {
        OpenMenuKeybind = null;
        Instance = null;
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        PracticeNet.Handle(this, reader, whoAmI);
    }
}
