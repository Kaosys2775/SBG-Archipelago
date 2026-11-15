# ClientHarness

Runs the real `ApClient` (not the game) against a local Archipelago server and checks first connect, reconnect
replay, restart restore, the offline check queue and a refused login.

Run it with `..\Invoke-ClientHarness.ps1`. That script starts its **own** throwaway server (port 38290) and stops it
afterwards. Do not point the harness at the server you play on (`..\Start-TestServer.ps1`, port 38281): the harness
sends real location checks, and the rewards change that seed's items.

It needs no game and does not touch your game profile (saves go to a temp folder).
