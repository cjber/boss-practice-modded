using System.IO;
using Microsoft.Xna.Framework.Input;
using Terraria;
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
            OpenMenuKeybind = KeybindLoader.RegisterKeybind(this, "OpenMenu", Keys.P);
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
