# Mini Bad Game

*Visual*

![Gameplay](Images/gameplay.gif)
<img width="1483" height="757" alt="image" src="https://github.com/user-attachments/assets/f50d3998-2638-49ea-9a88-5058dfb46994" />


## Overview of the Game

The idea of the project was  a first-person dungeon crawler in the vein of Dark Souls, scaled down to a very small project (hence the name *Bad Souls* in the scene). The player explores a two-floor stone dungeon on foot, fighting off patrolling enemies with a sword. Enemies walk set routes, notice the player when they get close and have a line of sight, then chase and attack. The goal is to survive and cut down every enemy in the dungeon. Genre of the game is a first-person melee action game.

The main parts of the game are:

- **Player** – a first-person character moved with the keyboard and mouse. It can walk, sprint and jump, and has 100 health.
- **Sword** – a sword model attached to the camera. It swings when the player attacks and damages whatever the camera is pointing at, up to 2.5 units away.
- **Enemies** – 16 enemies placed around the dungeon, each with 20 health. They patrol between points, chase the player when spotted and hit for 10 damage. The player can dodge a hit by moving away before it lands.
- **Dungeon** – a two-floor level built from modular dungeon pieces, with stairs, pillars, gates and torches. It is generated from a text map by an editor tool.
- **Health and Health Bar** – both the player and the enemies use the same health system, and the player's health is shown with a smooth sliding bar on the screen.

Game features:

- Enemy AI with three states: patrol, chase and attack
- Enemies only spot the player if nothing is blocking the view
- Enemies lose interest when the player gets far enough away
- Attacks have a delay so the hit matches the swing, giving a chance to dodge
- Dead enemies play a death animation and are removed from the game
- The whole dungeon can be rebuilt from a text layout using one menu button

## Running It

- Download Unity **6000.5.3f1** (Unity 6) using the Unity Hub
- Clone or download the project
- Open the project folder (`Mini-Bad-Game`) from the Unity Hub
- Open the scene `Assets/Scenes/Bad souls.unity` and press Play
- The game requires a computer with a mouse and keyboard

### Controls

| Action | Input |
|---|---|
| Move | WASD or arrow keys |
| Look | Mouse |
| Sprint | Left Shift |
| Jump | Space |
| Attack | Right mouse button |

## Project Parts

### Scripts

- **FirstPersonController** – used for walking, sprinting, jumping and looking around, and for sending the movement values to the animator
- **PlayerAttack** – used for the right click attack, the sword swing and for damaging what the player is looking at
- **Enemycontroller** – used for enemy patrolling, spotting and chasing the player, attacking and the death animation, using a NavMeshAgent
- **Health** – keeps track of health for any object, handles damage and healing, and tells other scripts when the health changes or the object dies
- **HealthBar** – listens to the player's health and moves the on-screen slider smoothly to match
- **LevelGenerator** (editor only) – builds the dungeon from a text layout. Use it from the top menu under *Tools > Bad Souls > Build Level*, and *Delete Generated Level* to remove it again

### Assets

- Dungeon pieces: Kenney Modular Dungeon Kit
- Player and enemy character model: Adventurer by madtrollstudio
- Sword models: PurePoly Free Swords
- Starter Assets (First Person and Third Person controllers) from Unity

Check the license of each asset pack before reusing them in your own project.

## Time Spent

| Task | Time it Took (in hours) |
|---|---|
| Setting up Unity, making a project in GitHub | 5 |
| Research and conceptualization of game idea | 1 |
| Searching for models and assets | 5 |
| Player movement and camera | 4-6 |
| Health system and health bar | 3 |
| Player sword attack and swing | 3-4 |
| Enemy AI (patrol, chase, attack) | 6 |
| Building the level generator(finder some one that had made a template for it) | 1 |
| Setting up the the level generator| 2 |
| Setting up the NavMesh and placing enemies | 2 |
| Playtesting and bugfixing | 3 |
| **All** | **29-32** |

## Known Issues

It is a bad game after all:

- The player freezes when they die, with no death screen or restart
- The mouse stays locked to the window the whole time, so there is no menu or pause
- Attacks use the camera's centre line, so it can feel unforgiving at the edges of the sword swing
- And the colliders or some thing are broken, so the enemies are the only ones that can deal damage.

## References

- [Unity NavMesh and AI Navigation documentation](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/index.html)
- [Unity Input System documentation](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/index.html)
- [Kenney Modular Dungeon Kit](https://kenney.nl/assets/modular-dungeon-kit)
