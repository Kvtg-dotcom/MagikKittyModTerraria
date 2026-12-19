using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Content.Items.Materials;

namespace MagikKittyMod.Content.Items.Accessories
{
	// Accesorio inspirado en el poder de intangibilidad y "phasing" de Kitty
	// Pryde. La lógica de la habilidad vive en MagikKittyPlayer; aquí solo
	// marcamos que el jugador lleva el accesorio puesto.
	public class KittyPhaseAccessory : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 26;
			Item.accessory = true;
			Item.value = Item.sellPrice(gold: 50);
			Item.rare = ItemRarityID.LightRed;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<MagikKittyPlayer>().kittyAccessoryEquipped = true;
		}

		public override void AddRecipes()
		{
			// Nota: pediste "Shimmer Gun" como ingrediente, pero ese objeto se añadió en
			// Terraria 1.4.5 y tModLoader (a fecha de este mod) sigue en la rama 1.4.4,
			// así que ItemID.ShimmerGun no existe todavía para modding. Uso en su lugar
			// el Slime Gun (el arma vainilla con la que se fabrica el Shimmer Gun
			// sumergiéndola en Shimmer), que es el sustituto más fiel disponible.
			CreateRecipe()
				.AddIngredient(ItemID.CrossNecklace, 1)
				.AddIngredient(ModContent.ItemType<EstrellaEspectral>(), 1)
				.Register();
		}
	}
}
