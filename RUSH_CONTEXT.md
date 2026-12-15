# RUSH — Game Design & Development Reference

> This document is the central reference for the game's vision. Keep it updated when major design decisions are made. Do not change the core concept without discussing it first.

## Game Concept

RUSH is a first-person college life and fraternity simulator inspired by *Schedule 1*. The player starts as a freshman in a fictional American college town and works their way into a fraternity, builds relationships, earns money, completes quests, throws parties, upgrades the fraternity house, recruits members, and eventually becomes fraternity president.

## Gameplay Pillars

- First-person exploration and physical interactions.
- NPCs with personalities, dialogue, relationships, and daily routines.
- Quests and progression.
- Fraternity recruitment and management.
- Parties, events, and social activities.
- Money, purchases, upgrades, and reputation.
- A living college town with a day/night cycle.

## Progression

Freshman → Pledge → Brother → Officer → Vice President → President

## Visual Style

Colorful, stylized 3D graphics inspired by *Schedule 1*. Avoid overly simplistic low-poly visuals. Characters and environments should have personality and visual detail.

## World

The world will eventually include a college campus, fraternity row, dorms, student center, gym, bars, downtown, and other college locations. Build the world gradually rather than generating everything immediately.

## Fraternity House

The house should be physically explorable and upgradeable, with rooms such as:

- Living room
- Kitchen
- Basement
- Bedrooms
- Office
- Backyard

Purchased furniture and upgrades should physically appear in the world.

## Development Approach

- Build the game gradually, one working system at a time.
- Prioritize functional prototypes before creating polished assets.
- Keep systems modular so they can expand later.
- Reuse existing scripts and systems instead of unnecessarily recreating them.
- Avoid generating unnecessary assets, scenes, or complicated architecture.
- Do not implement major features unless specifically requested.
- Test changes and check for compilation errors.

## Current State

- **First-person player controller** (`Assets/_Project/Scripts/Player/`): movement, look, input, camera effects, and footstep audio. Create a player rig from **GameObject → RUSH → First-Person Player**.
- **Test level** (`Assets/Scenes/SampleScene.unity`): greybox scene with stairs, ramps, a crouch tunnel, jump boxes, and pushable crates, used for testing the controller.
- **Interaction** (`Assets/_Project/Scripts/Interaction/`): `PlayerInteractor` on the Player raycasts from the camera for any `IInteractable` and shows its prompt; E starts or ends the interaction. While an interaction stays open (e.g. a conversation), movement and look are paused and the cursor is freed for UI.
- **NPCs** (`Assets/_Project/Scripts/NPCs/`): `NPC` holds a name and an optional personality label. Story NPCs can leave the personality blank. `NPCDialogue` holds that NPC's own greeting, topics, and goodbye, edited in the Inspector. When a personality is set, the dialogue header shows it after the name, and `NPCNameplate` draws both above the character. `NPCRelationship` is a 0–5 standing (worst to best, starting at neutral in the middle). A reply can carry relationship points, but every current reply is 0, so talking does not move it yet. `NPCHealth` starts at 60. At 0 the NPC stops talking and `NPCRagdoll` releases the bone ragdoll.
- **StrongMan** (`Assets/Models/Strong+Man+Character@Orc Idle.prefab`): the character prefab used for every NPC and for the player's body. It idles on `Assets/_Project/Animations/StrongMan.controller`. Bone rigidbodies stay frozen until the NPC dies. A root capsule is the aim target.
- **Combat** (`Assets/_Project/Scripts/Combat/`): with the cursor locked, left click always plays the hook punch. `PunchEvents` on the body receives the animation events. Damage is 20 and is applied only if the crosshair is on a living NPC in range when the fist lands. Three punches knock an NPC out.
- **In the test scene:** Brad stands in front of the spawn, using the StrongMan model. He is a story NPC with his own conversation and no personality label. Finishing a conversation with him starts the quest "Visit the Fraternity House" once. The personality test lineup (Maya, Elliot, Grant, Luis, Sam) stands on the east side of the greybox, out of his way, also as StrongMan. The player keeps the first-person camera. On play it sits at the StrongMan's eyes, a short step forward of the face. The head stays on the model. The body is a child of the player and plays the same punch. A placeholder fraternity house is north of the test course; its entrance completes the quest.
- **Quests** (`Assets/_Project/Scripts/Quests/`): a `Quest` is Not Started, Active, or Completed, and can only activate once. `QuestGiver` starts one when a conversation ends. `QuestEntrance` completes one on interact. `QuestMarker` shows a marker only while the quest is active. `QuestTrackerUI` lists the active quest and shows a completion notice.
- **UI** (`Assets/_Project/Scripts/UI/`): `InteractionPromptUI` and `DialogueUI` (speaker, line, clickable numbered choices, and a relationship bar), under the scene's `HUD` canvas. The bar is labeled "Relationship:" plus the standing, on a red-to-green track with a tick, and it is shown only while a conversation is open. The scene has an `EventSystem` using the Input System UI module.
