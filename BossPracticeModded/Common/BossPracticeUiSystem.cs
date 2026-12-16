using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace BossPracticeModded.Common;

/// <summary>Owns the client UI state and draws the menu in an interface layer.</summary>
public class BossPracticeUiSystem : ModSystem
{
    public static BossPracticeUiSystem Instance => ModContent.GetInstance<BossPracticeUiSystem>();

    private UserInterface? ui;
    public BossPracticeUI? State { get; private set; }
    public bool IsOpen => ui?.CurrentState != null;

    public override void Load()
    {
        if (Main.dedServ)
            return;
        ui = new UserInterface();
    }

    public override void Unload()
    {
        ui = null;
        State = null;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (Main.dedServ || ui == null)
            return;
        if (Main.gameMenu)
        {
            if (ui.CurrentState != null)
                Close();
            return;
        }
        if (ui.CurrentState != null)
            ui.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (Main.dedServ)
            return;
        int index = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
        if (index < 0)
            index = layers.Count;
        layers.Insert(index, new LegacyGameInterfaceLayer(
            "BossPracticeModded: Menu",
            () =>
            {
                if (Main.gameMenu || ui?.CurrentState == null)
                    return true;
                ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            },
            InterfaceScaleType.UI));
    }

    public void Toggle()
    {
        if (Main.dedServ || Main.gameMenu)
            return;
        if (IsOpen)
            Close();
        else
            Open();
    }

    public void Open()
    {
        if (Main.dedServ || ui == null || Main.gameMenu)
            return;
        State = new BossPracticeUI();
        ui.SetState(State);
        Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuOpen);
    }

    public void Close()
    {
        if (ui == null)
            return;
        if (ui.CurrentState != null)
            Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuClose);
        ui.SetState(null);
        State = null;
    }

    public override void OnWorldUnload()
    {
        Close();
    }
}
