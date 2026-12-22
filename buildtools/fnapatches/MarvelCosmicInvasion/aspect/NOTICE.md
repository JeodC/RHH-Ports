# Aspect ratio support - license and provenance

The code in this folder adapts [orlax/marvel_invassion_4x3mod](https://github.com/orlax/marvel_invassion_4x3mod), which narrows the game's 480x270 view for 4:3 and AYANEO Pocket DMG screens. That mod injects its hooks with its own Cecil patcher; here they are MonoMod mixins, woven with the rest of the port's patches into the user's pristine assemblies.

What changed from the original:

- The width follows the display's aspect at 270 tall, clamped to 310-480. The options are AUTO, 16:9, 4:3 and SQUARE (310x270, the narrowest); squarer displays get bars.
- The setting can only be changed from the main menu.
- In static arenas the camera aims at the players, and the game eases it there.
- Rooms keep their 480 px width, and the camera leans off its path to show all of them.
- Enemies' distances from the player shrink with the view, and bosses and spawned enemies outside it walk in.
- Full-screen cinematics are centered through the position they draw at, not the offset the game shakes the screen with.
- Private members are reached from mixins merged into their types, not through reflection.

## Original license

MIT License

Copyright (c) 2026

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
