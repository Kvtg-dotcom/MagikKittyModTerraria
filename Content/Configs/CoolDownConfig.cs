using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace MagikKittyMod.Common.Configs
{
	public class CooldownConfig : ModConfig
	{
		// ClientSide: cada jugador elige su propio tamaño, no afecta a los demás.
		public override ConfigScope Mode => ConfigScope.ClientSide;

		[Label("Tamaño de las barras de habilidad")]
        [Tooltip("Tamaño de las barras de Magik y Kitty sobre el personaje.")]
        [DefaultValue(1.25f)]
        [Range(1f, 4f)]
        [Increment(0.25f)]
        public float BarScale;
	}
}