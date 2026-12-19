using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using MagikKittyMod.Content.Projectiles;
using Terraria.Localization;

namespace MagikKittyMod.Common.Players
{
	// Datos del jugador para los portales de Magik:
	//  - Lugar personalizado (tecla 9 del menu): un punto que guarda el jugador con una
	//    tecla. Se guarda con el personaje, uno por mundo, y pide confirmacion al reemplazarlo.
	//  - Regreso (tecla 0): el sitio desde el que entro al portal del Inframundo
	//    (o desde el que uso la habilidad estando ya en el Inframundo).
	//  - Temporizadores de multijugador (ver mas abajo).
	public class MagikSpotsPlayer : ModPlayer
	{
		// Si ya hay un lugar guardado, hay que pulsar la tecla otra vez en estos 5 segundos
		// para reemplazarlo (por si se ha pulsado sin querer).
		private const int ConfirmWindowTicks = 5 * 60;

		// Lugares guardados por el jugador: numero de mundo -> posicion.
		private readonly Dictionary<int, Vector2> customSpots = new Dictionary<int, Vector2>();

		private Vector2 returnPoint;
		private int returnPointWorldId = -1;

		// Ticks que quedan para confirmar el reemplazo del lugar guardado (0 = nada pendiente).
		private int overwriteConfirmTicks;

		// ---- Multijugador ----

		// Ticks de espera tras pedir un bioma al servidor. Mientras dura, el menu no se vuelve
		// a abrir (la respuesta del servidor llega unos instantes despues).
		public int biomeRequestPendingTicks;

		// Para no repetir cada tick el aviso de "solo el dueno del portal elige destino".
		public int waitMessageCooldown;

		// Tras un teletransporte lejano, el jugador se queda quieto un momento hasta que el
		// servidor le envia el terreno de la zona (si no, caeria a traves del suelo sin cargar).
		public int arrivalHoldTicks;

		public bool HasCustomSpot => customSpots.ContainsKey(Main.worldID);

		public bool TryGetCustomSpot(out Vector2 spot)
		{
			return customSpots.TryGetValue(Main.worldID, out spot);
		}

		// Solo vale si se guardo en el mundo en el que estas ahora.
		public bool HasReturnPoint => returnPointWorldId == Main.worldID;

		public Vector2 ReturnPoint => returnPoint;

		// ---- Viaje en espera ----
		// Mientras el servidor manda el terreno del destino, el viaje queda pendiente.
		public int pendingTravelTicks;
		public Vector2 pendingTravelDestination;
		public bool pendingTravelFromMenu;

		// Lo llama el portal normal justo antes de llevarte al Inframundo, y la habilidad
		// de Magik cuando se usa estando ya en el Inframundo.
		public void RememberReturnPoint(Vector2 point)
		{
			returnPoint = point;
			returnPointWorldId = Main.worldID;
		}

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (MagikKittyMod.MagikSaveSpotKeybind.JustPressed)
				OnSaveKeyPressed();
		}

		public override void PostUpdate()
		{
			if (pendingTravelTicks > 0)
			{
				pendingTravelTicks--;

				// El servidor no ha respondido en 5 segundos: se viaja igualmente.
				if (pendingTravelTicks == 0)
					MagikPortalHelper.Arrive(Player, pendingTravelDestination, pendingTravelFromMenu);
			}

			if (biomeRequestPendingTicks > 0)
				biomeRequestPendingTicks--;

			if (waitMessageCooldown > 0)
				waitMessageCooldown--;

			// Se acabo el tiempo para confirmar: no se cambia nada.
			if (overwriteConfirmTicks > 0 && --overwriteConfirmTicks == 0)
				Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.SaveSpotTimeout"), 200, 200, 200);
		}

		public override void PreUpdateMovement()
		{
			if (arrivalHoldTicks > 0)
			{
				arrivalHoldTicks--;
				Player.velocity = Vector2.Zero;
				Player.gravity = 0f;
			}
		}

		private void OnSaveKeyPressed()
		{

			bool replacing = HasCustomSpot;

			if (replacing && overwriteConfirmTicks <= 0)
			{
				// Ya hay un lugar guardado: primero se pide confirmacion.
				overwriteConfirmTicks = ConfirmWindowTicks;
				Main.NewText(Language.GetTextValue("Mods.MagikKittyMod.Messages.SaveSpotConfirmReplace", SaveKeyName()), 255, 190, 80);
				return;
			}

			overwriteConfirmTicks = 0;
			customSpots[Main.worldID] = Player.Center;

			Main.NewText(
				replacing
					? Language.GetTextValue("Mods.MagikKittyMod.Messages.SaveSpotReplaced")
					: Language.GetTextValue("Mods.MagikKittyMod.Messages.SaveSpotSaved"),
				150, 100, 255
			);

			for (int i = 0; i < 16; i++)
			{
				int d = Dust.NewDust(Player.position, Player.width, Player.height, DustID.YellowTorch, 0f, 0f, 100, default, 1.4f);
				Main.dust[d].noGravity = true;
				Main.dust[d].velocity *= 1.4f;
			}
		}

		// Nombre de la tecla que tiene asignada el jugador para guardar el lugar.
		private static string SaveKeyName()
		{
			List<string> keys = MagikKittyMod.MagikSaveSpotKeybind.GetAssignedKeys();
			return keys.Count > 0 ? keys[0] : "Guardar lugar";
		}

		public override void SaveData(TagCompound tag)
		{
			tag["spotWorlds"] = customSpots.Keys.ToList();
			tag["spotX"] = customSpots.Values.Select(v => v.X).ToList();
			tag["spotY"] = customSpots.Values.Select(v => v.Y).ToList();
		}

		public override void LoadData(TagCompound tag)
		{
			customSpots.Clear();

			var worlds = tag.GetList<int>("spotWorlds");
			var xs = tag.GetList<float>("spotX");
			var ys = tag.GetList<float>("spotY");

			for (int i = 0; i < worlds.Count && i < xs.Count && i < ys.Count; i++)
				customSpots[worlds[i]] = new Vector2(xs[i], ys[i]);
		}
	}
}