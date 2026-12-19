using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace MagikKittyMod.Content.Items.Armor.Magik
{
	// Pieza de cabeza del set de vanidad de Magik (Illyana Rasputin).
	[AutoloadEquip(EquipType.Head)]
	public class MagikHead : ModItem
	{
		public override void SetStaticDefaults()
		{
			// Hace que se siga dibujando todo el pelo del jugador debajo de la pieza
			// (en vez de que el pelo desaparezca al equiparla). Así solo se "sobreponen"
			// los cuernos, como pediste.
			ArmorIDs.Head.Sets.DrawFullHair[Item.headSlot] = true;
		}

		public override void SetDefaults()
		{
			Item.width = 18;
			Item.height = 18;
			Item.value = Item.sellPrice(silver: 50);
			Item.rare = ItemRarityID.Blue;
			Item.vanity = true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Silk, 5)
				.AddTile(TileID.Loom)
				.Register();
		}
	}
}
