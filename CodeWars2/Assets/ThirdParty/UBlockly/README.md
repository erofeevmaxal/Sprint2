# UBlockly

Source: https://github.com/imagicbell/ublockly
Commit: 5f3b2c550ca79011567b081a5b8e98e06e7f9fdd
License: Apache-2.0 (LICENSE.txt).

Vendored Source and UserData; upstream examples, tests and the bundled old
Newtonsoft DLL are omitted. Uses Unity's existing Newtonsoft package.

Local changes: Unity 6 prefab API and fonts, Input System mouse access,
workspace initialization/lifetime, optional local-runner controls,
prefab-based toolbox hit areas, and respect for non-deletable blocks.
Game block definitions and generated prefabs live in Assets/Game/Programming/Blocks.
The server ECS interpreter executes the programs; UBlockly supplies only the UI/model.
