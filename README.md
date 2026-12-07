# About this game
This is a game about building a secret underground mining colony, whichs primary goal is extracting a new unknown mineral called "Steamite", because of it's incredible energy yield.
The game is set in the end of the first industrial era and continues into the basics of electrification (WIP). 

### How download 
Download from [itch.io](https://isakobe.itch.io/steamite)

### How to play
- in the dev last build, in order to speed up iteration the main menu is skipped
- you can order humans to do some actions [press{key}]
    - {G} - enter digging mode - mark tiles for humans to excavate
    - {DEL} - enter deconstruction mode - remove buildings
    - open the bottom left menu (hamer button) and select different categories of buildings to place
        - watch humans take resources there and construct the buildings
        - nicer effects (WIP)
    - switch between different floor levels and construct elevators between the floors
    - click on an empty tile (white) to order all humans that can to move there

### Bug report
When you find a bug, or want to say something about this game, please tell me about it(discord - isakobe).



#### Credits
- Programing and Game Design - Richard Kopp
- Models - Vojta Liebich
- Music - [multiple artists](music-credits.txt)

### Performance rework
I wanted to make the game bigger so I'm currently working on a transition to an aproach that requires a lot less gameobjects.
#### Path to restoration
- [x] Grid
- [ ] Humans
    - selection
- [ ] Buildings
    - production buildings
    - elevators connect only after construction not after
- [ ] Chunks
    - remove them after emptying - **use a tag to detect the chunk, in after pickup**
    - selection 
        - keep a hash map of chunks by position 
        - test if there is any on the mouse position

- [ ] Trade
- [ ] Research
- [ ] Quests

- [ ] Pipes
- [ ] Saves
    - thanks to the ECS approach, I can basicly dump most of data and don't worry about it
    - and since new games already start from a dynamicly created save it won't be that hard
    
- [ ] Caveins
    - return an overlay texture
    - find a better trigger mechanic

### Planned additions
- path interruptions
- temperature and humidity overlays
- nicer shaders

![alt text](ReadMeImages/image.png)

![alt text](<ReadMeImages/Screenshot 2026-10-30 084235.png>)

![alt text](ReadMeImages/image-1.png)


### Tech stack
- Unity Engine
- C#
- ECS

### Terra
- Visit the ? button in game for help and testing changes
- Use keyboard keys to change selection modes
- default - selection, also sets destination for humans
- g - dig mark (WIP)
- h - tile toggle
- DELETE - deconstruction