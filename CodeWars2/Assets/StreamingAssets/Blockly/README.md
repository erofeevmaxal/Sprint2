# Offline Blockly compatibility probe

Blockly 13.3.0 from https://registry.npmjs.org/blockly/-/blockly-13.3.0.tgz.
Unmodified distribution files: blockly_compressed.js, blocks_compressed.js,
msg/ru.js and media/. Blockly Apache-2.0 license: vendor/LICENSE.

probe.html / probe.js belong to Sprint2. All assets load locally; no CDN or service
is required at runtime. This is an isolated integration probe, not a game-code editor.

The page tests loading, standard blocks, serialization and JS-to-C# callbacks.
It does not execute player programs, persist them, or connect to ECS/networking.
