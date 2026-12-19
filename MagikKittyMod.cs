using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using MagikKittyMod.Common.Players;
using MagikKittyMod.Common.Systems;

namespace MagikKittyMod
{
	// Clase principal del mod. Aquí se registran los Keybinds y se gestionan
	// los paquetes de red propios del mod (necesarios para multijugador).
	public class MagikKittyMod : Mod
	{
		public static ModKeybind MagikPortalKeybind { get; private set; }
		public static ModKeybind KittyPhaseKeybind { get; private set; }

		// Atajos "1" a "7" para elegir un bioma en el menú que aparece al entrar
		// en el portal del Inframundo (ver MagikHellPortal.cs). Usamos Keybinds
		// propios en vez de leer las teclas directamente porque es el mismo
		// mecanismo, ya probado, que usan MagikPortalKeybind/KittyPhaseKeybind.
		// Aviso: como "1"-"7" son también las teclas del inventario rápido,
		// pulsar una de ellas para elegir bioma también cambiará el objeto
		// seleccionado en la barra de accesos rápidos; es un efecto secundario
		// menor e inevitable de reutilizar esas teclas.
		public static ModKeybind[] MagikBiomeKeybinds { get; private set; }

		// Identificador del tipo de paquete de red que sincroniza el estado de
		// la fase de Kitty entre clientes (ver SendClientChanges en MagikKittyPlayer.cs).
		public const byte MessageType_KittyPhaseSync = 0;

		public static ModKeybind MagikDashKeybind { get; private set; }

		public static ModKeybind MagikSaveSpotKeybind { get; private set; }
		public override void Load()
		{
			// Antes usábamos "[" y "]" ("OemOpenBrackets"/"OemCloseBrackets"), pero esos
			// nombres de tecla dieron problemas. Usamos letras normales, que son las más
			// fiables de registrar como Keys de XNA/FNA.
			MagikPortalKeybind = KeybindLoader.RegisterKeybind(this, "Portal de Magik", "J");
			KittyPhaseKeybind = KeybindLoader.RegisterKeybind(this, "Intangibilidad de Kitty", "K");
			MagikDashKeybind = KeybindLoader.RegisterKeybind(this, "MagikDash", "Q");

			string[] biomeKeys = { "D1", "D2", "D3", "D4", "D5", "D6", "D7", "D8", "D9", "D0" };
			MagikBiomeKeybinds = new ModKeybind[biomeKeys.Length];
			for (int i = 0; i < biomeKeys.Length; i++)
			{
				MagikBiomeKeybinds[i] = KeybindLoader.RegisterKeybind(this, $"Bioma de Magik {i + 1}", biomeKeys[i]);
			}
			MagikSaveSpotKeybind = KeybindLoader.RegisterKeybind(this, "MagikSaveSpot", "N");
		}

		public override void Unload()
		{
			MagikPortalKeybind = null;
			KittyPhaseKeybind = null;
			MagikBiomeKeybinds = null;
			MagikDashKeybind = null;
			MagikSaveSpotKeybind = null;
		}

		// Recibe los paquetes de red propios de este mod. En el servidor,
		// además de aplicar el cambio, lo reenviamos al resto de clientes.
		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			byte messageType = reader.ReadByte();

			if (MagikNet.HandlePacket(messageType, reader, whoAmI))
			return;

			switch (messageType)
			{
				case MessageType_KittyPhaseSync:
				{
					byte playerIndex = reader.ReadByte();
					bool phasing = reader.ReadBoolean();
					int phaseTimer = reader.ReadInt32();
					var position = reader.ReadVector2();

					var modPlayer = Main.player[playerIndex].GetModPlayer<MagikKittyPlayer>();
					modPlayer.kittyPhasing = phasing;
					modPlayer.kittyPhaseTimer = phaseTimer;

					// Solo aplicamos la posición recibida a las copias remotas de
					// ese jugador (las que ven los demás). Nunca a nuestro propio
					// jugador local: ahí la posición ya la controla nuestra propia
					// simulación, y pisarla con un eco de red causaría justo el
					// "salto" que queremos evitar.
					if (playerIndex != Main.myPlayer)
						modPlayer.ReceiveNetworkPhasePosition(position);

					if (Main.netMode == NetmodeID.Server)
					{
						ModPacket relay = GetPacket();
						relay.Write(MessageType_KittyPhaseSync);
						relay.Write(playerIndex);
						relay.Write(phasing);
						relay.Write(phaseTimer);
						relay.WriteVector2(position);
						relay.Send(-1, whoAmI);
					}
					break;
				}
			}
		}
	}
}