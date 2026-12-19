using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Content.Items.Materials;

namespace MagikKittyMod.Common.GlobalNPCs
{
	// Hace que los enemigos del Inframundo suelten Almas del Infierno (10%),
	// pero solo cuando el mundo esta en Hardmode.
	public class AlmaDelInfiernoDrops : GlobalNPC
	{
		// Enemigos del Inframundo que pueden soltarla. Para anadir mas, basta con
		// meter su NPCID en la lista.
		private static readonly int[] UnderworldEnemies =
		{
			NPCID.Demon,
			NPCID.VoodooDemon,
			NPCID.FireImp,
			NPCID.Hellbat,
			NPCID.Lavabat,
			NPCID.LavaSlime,
			NPCID.BoneSerpentHead,
			NPCID.RedDevil, // Inframundo en Hardmode
		};

		// Probabilidad de caida: 1 entre 10 = 10%.
		private const int DropChanceDenominator = 10;

		public override void ModifyNPCLoot(NPC npc, NPCLoot npcLoot)
		{
			if (System.Array.IndexOf(UnderworldEnemies, npc.type) < 0)
				return;

			// Solo cae cuando el mundo esta en Hardmode (tras derrotar al Muro de Carne).
			npcLoot.Add(ItemDropRule.ByCondition(new Conditions.IsHardmode(), ModContent.ItemType<AlmaDelInfierno>(), DropChanceDenominator));
		}
	}
}