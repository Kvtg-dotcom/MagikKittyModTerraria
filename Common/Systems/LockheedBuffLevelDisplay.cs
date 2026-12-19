using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI.Chat;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Content.Buffs;
using Terraria.DataStructures;

namespace MagikKittyMod.Common.Systems
{
	// Dibuja el nivel de Lockheed ("lv.3") justo debajo del icono de su buff, con la
	// misma fuente pequena que usa el juego para el tiempo restante de los buffs.
	// Se engancha al buff sin modificar LockheedBuff.
	public class LockheedBuffLevelDisplay : GlobalBuff
	{
		public override void PostDraw(SpriteBatch spriteBatch, int type, int buffIndex, BuffDrawParams drawParams)
		{
			if (type != ModContent.BuffType<LockheedBuff>())
				return;

			LockheedPlayer lockheed = Main.LocalPlayer.GetModPlayer<LockheedPlayer>();
			string text = $"lv.{lockheed.Level}";

			DynamicSpriteFont font = FontAssets.ItemStack.Value;
			Vector2 size = font.MeasureString(text);

			// Centrado bajo el icono (el icono mide 32 px de ancho).
			Vector2 position = new Vector2(drawParams.Position.X + 16f - size.X / 2f, drawParams.TextPosition.Y);

			Color color = lockheed.IsMaxLevel ? new Color(255, 200, 60) : new Color(255, 225, 130);
			ChatManager.DrawColorCodedStringWithShadow(spriteBatch, font, text, position, color, 0f, Vector2.Zero, Vector2.One);
		}
	}
}