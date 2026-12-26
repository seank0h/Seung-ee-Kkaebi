# Seungee & Kkaebi (승이&깨비)

A cross-platform VR and mobile hide-and-seek game based on Korean folklore. One player guards the village in VR as the Jangseung **Seung-ee**. The other sneaks around it on a phone as the Dokkaebi **Kkaebi**.

[![Seungee and Kkaebi](teaser.png)](https://www.youtube.com/watch?v=LWdWkVZNUkc)

Game website: http://www.seungeenkkaebi.me/

## Guides

What each player has to do and how to play, with pictures.

| | 한국어 | English |
| --- | --- | --- |
| Mobile, Kkaebi | [모바일 안내](docs/mobile.ko.md) | [Mobile guide](docs/mobile.en.md) |
| VR, Seung-ee | [VR 안내](docs/vr.ko.md) | [VR guide](docs/vr.en.md) |

## Download and play

Get both files from the [latest release](https://github.com/jinwook31/Seung-ee-Kkaebi/releases/latest).

| Player | File | Needs |
| --- | --- | --- |
| VR | `SeungeeKkaebiVR-Windows.zip` | Windows PC, Meta Quest with Link or Air Link |
| Mobile | `SeungeeKkaebiMobile.apk` | Android 7.1 or newer |

Both devices must be on the same router. The PC may use a cable. No separate server is needed, because the VR game on the PC is the server.

1. VR player: extract the whole zip, connect the headset and run `SeungeeKkaebiVR.exe`. The first time, allow phones through the Windows firewall when the game asks.
2. VR player: touch **Play**. A 4-digit room code appears.
3. Mobile player: install and open the app, tap **Play**, enter the code and tap **Start**. The phone finds the PC by itself.
4. The game starts when the phone has joined. Both players return to the home screen 15 seconds after it ends.

Both home screens can switch between Korean and English.

The older [Alpha Version files](https://github.com/seank0h/Seung-ee-Kkaebi/releases/tag/AlphaVersion) use a different server and cannot join this version.

## Troubleshooting

- **Room not found:** check that both devices are on the same router and that the Windows firewall allows the game (UDP 47777 and 47778). Some public or school networks block traffic between devices. Use your own router there.
- **The game does not appear in the headset:** start Link before the game, and set Meta Horizon Link as the active OpenXR runtime in its settings.
- **The view is too high or too low:** set the floor height of the headset again.
- **Hands are not recognised:** check that hand tracking is on in the headset, put the controllers down and restart the game.
- **The connection drops:** the phone reconnects to the same room by itself. If the VR player restarts the game, a new code is made and the phone has to join again.

## Development

Unity 6000.3.28f1, Meta XR Core SDK 210, OpenXR and Unity Transport.

Open the `GDP-VRMobile` folder in Unity. For the VR game, open `Assets/Scenes/MainMenuVR` and press Play with Link on.

The **Seungee and Kkaebi** menu builds both versions: *Build VR (Windows)* and *Build Mobile (Android)*. The Android settings in this project are for Quest. Before building for phones, turn off OpenXR for Android in *XR Plug-in Management* and set the minimum API level to 25.

### Networking

`Assets/Scripts/Network` holds the network code, built on Unity Transport (UDP).

- `GameNetwork`: creates or joins a room, survives scene changes and reconnects.
- `NetworkSession`: one room. The host gives every player an id and a role and relays messages between players.
- `RoomDiscovery`: finds the PC on the local network from the room code (UDP 47777). The game itself uses UDP 47778.
- `RoomSettings`: room size, 1 VR and 1 mobile player for now. The session layer supports more players. The game scenes still show only one remote player.

Positions are streamed about 30 times per second. Game events use a reliable channel, so none are lost.

Tests: *Window > General > Test Runner > EditMode*.
