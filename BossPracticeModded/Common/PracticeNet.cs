using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

public enum PracticeMessage : byte
{
    SpawnRequest = 0,
    ClearRequest = 1,
    JumpRequest = 2,
    StateSync = 3,
    Notice = 4,
}

/// <summary>Small request/state packets for multiplayer clients; singleplayer calls the service directly.</summary>
public static class PracticeNet
{
    public static void SendSpawn(int npcType, int percent, bool phaseMode)
    {
        Mod? mod = BossPracticeModded.Instance;
        if (mod == null)
            return;
        ModPacket packet = mod.GetPacket();
        packet.Write((byte)PracticeMessage.SpawnRequest);
        packet.Write(npcType);
        packet.Write(BossCatalog.ClampPercent(percent));
        packet.Write(phaseMode);
        packet.Send();
    }

    public static void SendClear()
    {
        Mod? mod = BossPracticeModded.Instance;
        if (mod == null)
            return;
        ModPacket packet = mod.GetPacket();
        packet.Write((byte)PracticeMessage.ClearRequest);
        packet.Send();
    }

    public static void SendJump(int percent, bool phaseMode)
    {
        Mod? mod = BossPracticeModded.Instance;
        if (mod == null)
            return;
        ModPacket packet = mod.GetPacket();
        packet.Write((byte)PracticeMessage.JumpRequest);
        packet.Write(BossCatalog.ClampPercent(percent));
        packet.Write(phaseMode);
        packet.Send();
    }

    public static void BroadcastState()
    {
        if (Main.netMode != NetmodeID.Server)
            return;
        Mod? mod = BossPracticeModded.Instance;
        if (mod == null)
            return;
        BossCatalogSystem system = BossCatalogSystem.Instance;
        ModPacket packet = mod.GetPacket();
        packet.Write((byte)PracticeMessage.StateSync);
        system.WriteState(packet);
        packet.Send();
    }

    private static void SendNotice(Mod mod, int toClient, string message)
    {
        ModPacket packet = mod.GetPacket();
        packet.Write((byte)PracticeMessage.Notice);
        packet.Write(message);
        packet.Send(toClient);
    }

    public static void NotifyAll(string message, Color color)
    {
        if (Main.netMode == NetmodeID.Server)
            ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(message), color);
        else if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(message, color);
    }

    public static void Handle(Mod mod, BinaryReader reader, int whoAmI)
    {
        PracticeMessage message = (PracticeMessage)reader.ReadByte();
        switch (message)
        {
            case PracticeMessage.SpawnRequest when Main.netMode == NetmodeID.Server:
                {
                    int npcType = reader.ReadInt32();
                    int percent = reader.ReadInt32();
                    bool phaseMode = reader.ReadBoolean();
                    Player player = whoAmI >= 0 && whoAmI < Main.maxPlayers ? Main.player[whoAmI] : Main.LocalPlayer;
                    string reply = PracticeService.SpawnForPlayer(player, npcType, percent, phaseMode);
                    SendNotice(mod, whoAmI, reply);
                    break;
                }
            case PracticeMessage.ClearRequest when Main.netMode == NetmodeID.Server:
                {
                    string reply = PracticeService.Clear();
                    SendNotice(mod, whoAmI, reply);
                    break;
                }
            case PracticeMessage.JumpRequest when Main.netMode == NetmodeID.Server:
                {
                    int percent = reader.ReadInt32();
                    bool phaseMode = reader.ReadBoolean();
                    string reply = PracticeService.JumpToPhase(percent, phaseMode);
                    SendNotice(mod, whoAmI, reply);
                    break;
                }
            case PracticeMessage.StateSync when Main.netMode == NetmodeID.MultiplayerClient:
                {
                    BossCatalogSystem.Instance.ReadState(reader);
                    break;
                }
            case PracticeMessage.Notice when Main.netMode == NetmodeID.MultiplayerClient:
                {
                    string text = reader.ReadString();
                    Main.NewText(text, new Color(255, 222, 150));
                    break;
                }
        }
    }
}
