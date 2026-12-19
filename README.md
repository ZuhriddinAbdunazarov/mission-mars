# Mission Mars: The 2-Year Window

A Junior Astronaut Mission Trainer built in Unity 6 for the **NASA Space Apps Challenge 2026**. It comes with an illustrated handbook for kids aged 7–12.

**▶ Play it in your browser: [spacefrontier01.netlify.app](https://spacefrontier01.netlify.app)**

**📖 Read the book online (HTML): [mission-mars-storybook.vercel.app](https://mission-mars-storybook.vercel.app/?motion=on)** · [open the PDF](https://mission-mars-storybook.vercel.app/Mission_Mars_Handbook.pdf) (44 pages)

**🪐 Game guide, all 8 missions: [mission-mars-book.vercel.app](https://mission-mars-book.vercel.app/?motion=on)**

**🎤 [Presentation](Presentation/)** (12 slides with speaker notes)

## 🎤 Presentation (2 minutes, right here on GitHub)

[![Mission Mars presentation: a rocket above Mars](Presentation/slides/01-title.jpg)](Presentation/)

**[Open the presentation →](Presentation/)** · [PDF](Presentation/Mission_Mars_Presentation.pdf) · [PowerPoint](Presentation/Mission_Mars_Presentation.pptx)

**How to use it:** kids read the *Junior Astronaut Handbook* (`Book/`) first, then practise in the game. The puzzles in the game use the same questions as the quiz in the book.

## The story
1. A Saturn V launches from Earth and crashes on Mars. The wreck stays at the crash site.
2. The player survives a **real solar flare** taken from NASA DONKI by running to the shielded bunker.
3. The player carries in **MOXIE** (to make oxygen) and an **ice-to-water machine**.
4. The player finds 3 rocket details scattered across Mars and solves a puzzle for each one. A new rocket is built on the pad from those details.
5. The player faces dust storms and meteor showers, waits for the Earth–Mars launch window (about every 26 months), and flies home.

## Real NASA data
The data sources are listed in [`DATA_SOURCES.md`](DATA_SOURCES.md) and on the in-game **NASA DATA** screen:
- DONKI (solar flares)
- Curiosity RAD (radiation dose)
- MOXIE (making oxygen)
- MRO SHARAD (underground ice)
- Opportunity (the 2018 dust storm)
- NASA 3D Resources (models)

## Project layout
- `MissionMars/`: the Unity 6000.0 project (URP). Everything is built at runtime by `Assets/_Project/Scripts`.
- `Book/`: the handbook (PDF) and the links to read it online.
- `Presentation/`: the presentation (12 slides to read on GitHub, plus PDF and PowerPoint).

## Third-party assets
Some assets used in the demo build are **not included in this repository**, because their licences don't allow sharing the original files:
- the CGTrader rocket model;
- the 8K Earth textures;
- the space panorama;
- the asteroid pack.

The game falls back to NASA models and textures when these files are missing.

The "Astronaut" model is by Jungle Jim (Sketchfab, CC-BY).

*Not an official NASA product.*
