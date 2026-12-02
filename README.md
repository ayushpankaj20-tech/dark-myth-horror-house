# DARK MYTH : HORROR HOUSE

**A first-person horror puzzle game by AYUSH PANKAJ - SOLO GAME DEV**
GitHub: [ayushpankaj20-tech](https://github.com/ayushpankaj20-tech) (GitHub_Ayush_Here)

Made in Unity 6 for the **2026 Annual Jam** (itch.io). Windows + Web.

---

You wake up on the kitchen floor of an old house at night. Something **tall** walks the halls above you, and something **below** crawls through the flooded cellar, listening.
Read the notes left behind, collect the torn map pieces, solve the house's puzzles and get out - or find out what the house is hiding.

## Features

- **Two endings** - escape through the estate gate, or uncover the secret behind the shrine.
- **Two enemies with their own senses**
  - **The tall one** sees you, hears you and charges. He naps, he gets hungry (every 2:30 he eats from his food bowl - a sleeping pill in the meat knocks him out), and he carries keys you need.
  - **The crawler** lives in the basement. It is blind, but it hears every footstep, landing and squeaking valve.
- **About 20 puzzles and locks** across 4 floors and the grounds: fuses, portraits, a grandfather clock, a piano melody, a safe, planters, a shed padlock, boiler valves, a well winch and a shrine door with three locks.
- **One pocket and one hand** - every item is a choice. Carry, swap, drop, come back.
- **5 days** - get caught and you wake up again... until the days run out.
- **Freedom mode** - no enemies, just the house and its puzzles.
- Hiding spots, safe rooms for reading notes, a poker that bends after 3 hits, a crawl space, a hole in the floor, and a lot of darkness. Your flashlight is always on - you'll need it.

## Controls

| Key | Action |
|---|---|
| W A S D / Mouse | Move / look |
| Shift | Run (tires you) |
| C | Crouch (quieter, fits through low spaces) |
| E | Use: open, pick up, hide |
| 1 | Swap pocket and hand |
| G | Put down what you hold |
| Tab | Notes and map pieces (R to read - only while hidden or in a safe room) |
| Left / right click | Swing / throw the poker |
| Esc | Pause and settings |

## Play

- **itch.io:** - (https://ayushpankaj20-tech.itch.io/dark-myth-horror-house-game)
- **Windows:** download the zip, unzip, run `DarkMyth_HorrorHouse.exe`.
- **Web:** plays in the browser on itch.io (best in Chrome / Edge / Firefox on a desktop).

## Open the project

1. Unity **6000.6.11f1** with Windows and WebGL build support.
2. The Mixamo characters are **not in this repo** (Mixamo files may not be redistributed). Download the two characters and their animations from [mixamo.com](https://www.mixamo.com) into
   `Assets/_Project/ThirdParty/Mixamo/Chaser` and `Assets/_Project/ThirdParty/Mixamo/Crawler`.
3. In Unity: **HH > Rebuild ALL** builds the whole house scene from code (`Assets/_Project/Scripts/Editor/HHBuilder.cs`).
4. **HH > Ship** has the graphics pass, the import optimizer and the Windows / Web builds.
5. All note and story texts are in `Assets/_Project/Resources/Notes/notes.txt`.

## Credits and jam rules

- Game design, story and every note text: **Ayush Pankaj**.
- **AI disclosure:** the C# code was written with AI assistance (Claude, by Anthropic). **No AI-generated art, models, textures, sounds or music** - every asset is human-made and free / CC0:
  Quaternius, Kenney, ambientCG, Poly Haven, Mixamo, OpenGameArt sound and music artists, a CC-BY piano model from Sketchfab, and the Special Elite and Inter fonts.
- The full list with authors and licenses is in [CREDITS.md](CREDITS.md). Third-party assets keep their own licenses.
