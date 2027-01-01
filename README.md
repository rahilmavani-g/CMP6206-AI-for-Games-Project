# CMP6206 AI for Games Project - Stalker

## 1. Project name
**Stalker**. A small Unity stealth level where two AI agents play against each other: an alien that hunts and a survivor that tries to escape. Inspired by *Alien: Isolation*.

## 2. Description
- **Alien (enemy):** hunts the survivor by sight and sound. Built with a **finite state machine** (Patrol, Chase, Search, Investigate).
- **Survivor (player AI):** has to find randomly placed keycards, avoid the alien and reach the exit. Built with a **behaviour tree**. Has a Human/AI toggle so I can control it for testing.
- **Swarm:** a group of small creatures using **flocking (boids)**. They scatter when the survivor gets close, and the noise attracts the alien.

**How a round ends:** the survivor escapes with every key, the alien catches it, or 3 minutes run out. `RoundManager` records the result and restarts the level.

### Approaches used
| Approach | Where | Why I chose it |
|---|---|---|
| Finite state machine | Alien | It has a few clear modes and does one thing at a time |
| One-slot stack FSM | Alien, Investigate | It can check a noise and then go back to what it was doing |
| Behaviour tree | Survivor | It has to re-check its priorities every frame (danger comes before keys) |
| A* pathfinding | Both agents | Finds the shortest path while checking far fewer nodes than UCS (see section 7) |
| Breadth-first search | Grid | Finds the nearest walkable square when a target is too close to a wall |
| Utility scoring | Survivor, choosing a locker | Compares lockers by distance from the alien and length of the run |
| Flocking | Swarm | Group movement from simple rules, with no leader |

### Survivor behaviour tree
The tree is checked from top to bottom every frame, and the first branch that applies is used.
```
Selector
├── Hidden?                    -> Stay hidden until the alien has gone
├── Needs cover?               -> Run to the best locker (or flee if there isn't one)
├── Has every key?             -> Go to the exit
├── Knows where a key is?      -> Get the nearest key (wait if the swarm is in the way)
└── Explore a random room
```

### Senses
| Agent | Sense | How it works |
|---|---|---|
| Alien | Sight | Distance -> angle -> Linecast against walls (cheapest check first) |
| Alien | Hearing | Player noise radius (silent/walk/run) and noise from the swarm |
| Alien | Memory | Last known position, and whether it saw the survivor get into a locker |
| Survivor | Sight | Same method, used for the alien, keys and swarm |
| Survivor | Motion tracker | Short range in every direction, including through walls |
| Survivor | Memory | Keys it has seen, rooms it has visited, and when it last noticed the alien |

### Movement and presentation
- **Path improvements:** agent radius padding keeps paths away from walls, and SphereCast smoothing gives straight lines instead of a staircase.
- **Animation:** blend trees (idle/walk/run) for both characters.
- **State labels:** text above each agent shows its current state or action.
- **Cameras:** top view, survivor view and alien view.

## 3. Target game engine
Unity 6 (3D, C#, URP) with the Unity `.gitignore` from https://github.com/github/gitignore.

## 4. How to run
1. Open the project in Unity 6 and open the `GameScene` (Level 1) or `Level_2` scene.
2. Press Play. The AI controls the survivor by default. To play yourself, untick **Ai Controlled** on the Player.

| Key | Action |
|---|---|
| C | Switch camera (top, survivor, alien) |
| WASD | Move (human mode) |
| Left Shift | Run, which is louder (human mode) |
| E | Get in or out of a nearby locker (human mode) |
| B | Run the search benchmark (results appear in the Console) |

**Debug gizmos (Scene view):** alien view cone (yellow = can't see the survivor, red = can), grid (green = walkable, red = blocked), survivor noise (cyan), motion tracker (yellow circle) and A* path (black).

**Windows build:** open the `bin` folder and run the `.exe`. Keep all the files in the folder together.

| Key | Action |
|---|---|
| H | Switch between AI and human control |
| 1 / 2 | Load Level 1 / Level 2 |
| Esc | Quit |

## 5. Research
In *Alien: Isolation* (Creative Assembly, 2014), a director always knows where the player is but only gives the alien hints. The alien has to find the player with its own senses, and retreats to the vents when a "menace" gauge peaks (Thompson, 2017). The real game uses a behaviour tree, which is why my second agent uses one: I can compare an FSM (alien) and a behaviour tree (survivor) in the same project.

**FSM:** the alien is only in one state at a time and moves between them when something happens, such as seeing or hearing the survivor (Bevilacqua, 2013). A basic FSM forgets what it was doing before, so I store the previous state when it investigates a noise.

**Why A\*:** BFS ignores step costs and UCS searches in every direction (GeeksforGeeks, no date). A* expands the node with the lowest f = g + h. It is still optimal because straight-line distance never overestimates, so it is admissible (Hart, Nilsson and Raphael, 1968), but it checks far fewer nodes because it is aimed at the goal. I tested this in section 7.

## 6. Methodology / planning
I use a Kanban board (To Do / In Progress / Done). Dated images of the board are in the `Docs` folder. I build one feature at a time and test it before moving on. I moved it all to Trello to track the final tasks.

**Trello Board:** https://trello.com/b/CNEnQF1u/

1. Scene, WASD player, alien moves to player ✅
2. Alien vision (view cone + line of sight) ✅
3. Alien FSM (Patrol, Chase, Search) ✅
4. Grid pathfinding (A*, agent radius, path smoothing) ✅
5. Level (sci-fi kit), alien model and animations ✅
6. Alien hearing + one-slot stack FSM (Investigate) ✅
7. Behaviour tree framework ✅
8. Survivor AI: hiding, motion tracker, random keys, exploring, exit ✅
9. Flocking swarm (boids) ✅
10. Lockers, state labels, survivor model, cameras ✅
11. Second level and balance testing ✅
12. Search comparison (BFS, UCS, A*) ✅
13. Unit tests and `.editorconfig`
14. Windows build, reflective video and write-up

**Changes to the plan:** I dropped the dynamic doors and the Director. I took this decision based on how much time I had left before the project was due and prioritising testing, measurements and the video, since those would be worth more than an unfinished feature.

**Quality assurance:**
- **Unit tests:** 6 EditMode tests (Unity Test Framework) covering the behaviour tree, A* and BFS. All pass.
- **Linting:** an `.editorconfig` keeps the C# formatting consistent.
- **Code reviews:** feature branches merged with pull requests. It is self-reviewed.

## 7. Testing and results
All AI vs AI rounds below were run at Time Scale 2. An earlier test at Time Scale 10 was thrown away, because each frame covered so much time that the agents moved over a metre per frame.

### Test 1: which search algorithm is best?
Average of 36 routes between the 9 explore points in each level.

| Level | Algorithm | Nodes expanded | Path cost | Time |
|---|---|---|---|---|
| 1: dead ends | BFS | 885 | 32.50 | 0.92 ms |
| 1: dead ends | UCS | 908 | 30.06 | 1.44 ms |
| 1: dead ends | **A\*** | **122** | **30.06** | **0.19 ms** |
| 2: loops | BFS | 1009 | 31.06 | 1.02 ms |
| 2: loops | UCS | 1015 | 27.93 | 1.75 ms |
| 2: loops | **A\*** | **112** | **27.93** | **0.19 ms** |

- A* found paths of the same cost as UCS but expanded 87% fewer nodes in Level 1 and 89% fewer in Level 2.
- BFS paths were 8% longer in Level 1 and 11% longer in Level 2.

**Why:** UCS and A* both always find the cheapest path, so their path costs match. UCS only looks at the distance travelled so far (g) and expands in every direction. A* adds a guess of the distance left (h), so it expands towards the goal and checks far fewer nodes. BFS finds the path with the fewest steps, not the shortest distance, because it treats a diagonal step the same as a straight one.

Opening up Level 2 gave UCS more walkable squares to search, but gave A* shorter and more direct routes to the goal. That is why UCS expanded more nodes in Level 2 and A* expanded fewer.

### Test 2: does the AI work in different levels?
Same AI and same settings. Level 1 has dead ends. Level 2 has extra gaps in the walls, so rooms connect in loops.

| Level | Rounds | Escaped | Caught | Timeout |
|---|---|---|---|---|
| 1: dead ends | 48 | 3 (6%) | 45 (94%) | 0 (0%) |
| 2: loops | 55 | 17 (31%) | 35 (64%) | 3 (5%) |

**Why:** in Level 2 the survivor has more ways to run. If the alien comes in through one gap, it can leave the room through a second exit. In Level 1 the rooms have one way out, so it gets trapped.

**Settings used:**

| Survivor | Value | Alien | Value |
|---|---|---|---|
| Walk speed | 5 | Patrol speed | 4 |
| Run speed | 9 | Investigate speed | 5 |
| View distance / angle | 12 m / 120° | Chase speed | 6 |
| Motion tracker range | 8 m | View distance / angle | 13 m / 90° |
| Danger radius | 6 m | Catch distance | 2 m |
| Safe distance | 12 m | Witness time | 1 s |
| Walk / run noise | 6 m / 12 m | Search time | 4 s |

### Test 3: balancing the lockers
| Version | Level | Rounds | Escaped | Caught | Timeout |
|---|---|---|---|---|---|
| Lockers are always safe | 1 | 46 | 5 (11%) | 0 (0%) | 41 (89%) |
| Alien remembers which locker, survivor avoids being watched | 1 | 15 | 0 (0%) | 14 (93%) | 1 (7%) |
| Level with loops | 2 | 32 | 4 (13%) | 26 (81%) | 2 (6%) |
| More careful survivor | 2 | 55 | 17 (31%) | 35 (64%) | 3 (5%) |

**What this showed:** when lockers were always safe, the alien could never end the round, even if it saw the survivor get in. That was far too big an advantage for the survivor, so it had to be nerfed.

I also adjusted some speeds while balancing, so the differences between these rows are not only caused by the change named in each one.

### Limitations
- The A* open set is a List, so finding the lowest f gets slow as it grows. A priority queue would be faster.
- The number of rounds is different in each test, and keys and movement are random, so small differences may be luck.

## 8. Progress
**20/10/2026 - Scene and movement.** Added a test scene, player movement and an alien that moves towards the player using vectors. Had an Input System error and fixed it by setting Active Input Handling to Both. The alien cheated (always knew where the player was). Decided the player will also be an AI agent.

**24/10/2026 - Vision and FSM.** Added the vision cone (distance, angle, Linecast) with gizmos, then memory of the last known position. Built an FSM with Patrol, Chase and Search. Bug: the search timer was reset every frame so the alien searched forever; fixed by setting the timer once when entering the state. Learned the difference between "on enter" and "every frame" logic, which is a weakness of enum + switch FSMs.

**04/11/2026 - Grid.** Built a grid over the level, marking nodes blocked with `Physics.CheckSphere` on the Walls layer. Added `NodeFromWorldPoint` and `GetNeighbours`. Bug: a NullReferenceException because I used the grid before checking it existed; fixed by doing the null check first.

**11/11/2026 - A\* pathfinding.** Implemented A* with an open set, closed set and parent links to retrace the path. The alien now walks around walls. It hugged corners, so I added an agent radius to the grid, and it zig-zagged, so I added raycast smoothing (later a SphereCast so the alien's whole body fits, not just a thin line). Also fixed a crash when the path was empty.

**20/11/2026 - Level and alien model.** Replaced the grey box level with a modular sci-fi kit and checked the grid still reads it correctly. Replaced the capsule with a Mixamo character and set up an Animator blend tree driven by the FSM. Added separate patrol and chase speeds and smooth turning. A texture over 100 MB from an unused HDRP demo folder blocked my commit, so I removed the folder.

**08/12/2026 - Hearing sensors.** Implemented Hearing for the alien, using the distance approach and 3 different noiseRadius (quiet, walk, run). The player draws a cyan sphere gizmos to visualise the current noiseRadius when it walks. The Investigate state, and previousState solving the Lecture 2 "ant problem". Testing:- I tested the feature 3 times, 1. after implementing radius in the player, I tested whether the gizmos works. 2. I made the reference to the Alien and tested whether it can listen to the noise by Logs. 3. I tested after implementing 'Investigate' state where the Alien runs towards the Player as soon as it hears the steps. Worked on the Hearing branch and merged with pull request #1.

**15/12/2026 - Hiding and motion tracker.**
Added hiding spots. The survivor scores each one by how far it is from the alien, skips any where the path goes too close to the alien, and picks the best one left. I also added a motion tracker, because the survivor couldn't sense the alien when it was behind it and sometimes walked straight into it.

Problem 1: every hiding spot was rejected. Some were on unwalkable squares and they had colliders on them. I moved them onto walkable squares and removed the colliders.

Problem 2: the alien froze when the survivor stood close to a wall. That square was blocked, so A* couldn't find a path. I added a BFS that finds the nearest walkable square and uses that as the target.

**What I learned:** Logging why something fails is quicker than guessing. The Console showed me every spot was being rejected, so I knew where to look.

**16/12/2026 - Random keys and exploring.**
Keys now spawn at random points, so the survivor has to search for them. It explores rooms in a random order, looks around in each one, and only remembers keys it has actually seen. I made the alien's patrol random too, so the two agents don't repeat the same loop every round.

Problem: my first version picked a random number from a fixed range. There were only 8 spawn points and the list gets shorter each time a key is placed, so it could pick one that didn't exist. I changed it to use the number of points left in the list.

**What I learned:** Not to use fixed numbers for lists that change size.

**18/12/2026 - Exit and round results.**
The survivor goes to the exit once it has every key, and the alien can now catch it. I added a RoundManager that records each result, works out the escape rate and restarts the level, so I can leave it running to collect data.

Problem 1: the alien seemed too slow when chasing. My speed log showed 3, but I had put it inside the Investigate state, so it wasn't measuring the chase. The alien was often investigating instead of chasing, and its investigate speed was lower than its patrol speed. I raised it, and made the alien keep chasing if it can still hear the survivor.

Problem 2: the alien's model went into the walls. The model is wider than the space I was leaving next to walls, so I increased the body radius and the grid padding together.

**What I learned:** A measurement in the wrong place can point you to the wrong problem.

**21/12/2026 - Flocking swarm.**
Added a swarm using boids with separation, alignment and cohesion. The swarm scatters when the survivor gets close, and the alien can hear it, so it can give the survivor away. The survivor checks if the swarm is on its route, and picks another room or waits.

Problem: the boids went through the walls even with the wall mask set. Steering only turns them gradually, so they could still reach the wall. I raised the ray off the floor and added a second check that bounces them off the wall before they move into it.

**What I learned:** Steering is only a suggestion, so things that must never happen need a hard rule too.

**22/12/2026 - Lockers and state labels.**
Added labels above both agents that show what they are doing, which made debugging much easier. The hiding spots now have locker models, and I can hide with E in human mode.

Problem: the swarm still scattered when the survivor was hidden nearby. The noise could keep bringing the alien back, so the survivor might never come out. Now the swarm ignores a hidden survivor.

**What I learned:** When agents react to each other, a small detail in one can break another.

**29/12/2026 - Survivor model, cameras, balancing and Level 2.**
Added a Mixamo survivor with idle, walk and run animations, and cameras for the survivor's and alien's view. Most of the day went on balancing the lockers (results in section 7, Test 3).

Problem 1: the survivor kept changing its mind on the way to a locker. It only stayed scared for 3 seconds after losing sight of the alien, then went back to exploring. Now it commits to a locker once it has picked one. It also came out while the alien was in the same room, so now it checks there is a wall between them first.

Problem 2: the lockers became too safe. In 46 rounds nobody was caught and 41 timed out. I had noticed that the alien could watch the survivor get into a locker and then just walk away, which looked dumb. Now the alien remembers if it saw the survivor get in, and goes to get it.

Problem 3: then the survivor got caught nearly every time, so I made it avoid lockers the alien can see. It still didn't escape once in 15 rounds. The rooms only had one way out, so it was getting trapped. I built Level 2 with more gaps in the walls and made the survivor more careful, and it escaped in 31% of 55 rounds.

**What I learned:** If hiding has no risk, the alien can never win. Fixing the AI also wasn't enough, because the map itself was trapping the survivor.

**31/12/2026 - Measurements.**
Ran the final settings in Level 1 to compare it with Level 2, and the survivor escaped in 6% of rounds instead of 31%. I also wrote a benchmark that runs BFS, UCS and A* on the same 36 routes in both levels. A* found paths of the same cost as UCS but expanded 87-89% fewer nodes.

Problem: my first Level 2 benchmark results were exactly the same as Level 1, even the times. I had copied the old log, so I cleared the Console and ran it again.

**What I learned:** To check results that look too perfect. Two runs with identical times can't both be real.

## 9. Feedback
#### Milestone 1
Tutor feedback:
1. Justify why I'm choosing the methods and strategies (e.g. are they optimal?).
2. Test the AI in different levels to find out if it's working.
3. Look for a suitable level (no need to worry about modelling).
4. Get it working first before broadening the approaches.

What I did about it:
1. I now explain my choices in section 5, e.g. why A* (optimal with an admissible heuristic, fewer nodes than UCS).
2. I built a second level and ran the same AI in both (section 7, Test 2).
3. I used a ready-made modular sci-fi kit instead of modelling.
4. I built one feature at a time (vision-> memory -> FSM -> grid -> A*) and only moved on once each one worked.

#### Milestone 2
No feedbacks were received.

#### Milestone 3
1. Refine Readme.MD to include the approaches in a clearer way.
2. Include linting / code reviews.

What I did about it:
1. I added tables for the approaches and senses, and a diagram of the behaviour tree (section 2).
2. I've formatted, reviewed and tested the code structure and all 6 tests passed in a new branch called "qa-tests" with pull request. (section 6).

## 10. References
- Bevilacqua, F. (2013) *Finite-State Machines: Theory and Implementation*. Available at: https://code.tutsplus.com/finite-state-machines-theory-and-implementation--gamedev-11867t (Accessed: 20 October 2026).
- CMP6206 lecture slides 1–8, Agents and Sensors lab and Maths for AI: Vectors lab (Birmingham City University, 2026).
- Creative Assembly (2014) *Alien: Isolation*. [Video game]. Tokyo: SEGA.
- GeeksforGeeks (no date) *Uninformed Search Algorithms in AI*. Available at: https://www.geeksforgeeks.org/artificial-intelligence/uniformed-search-algorithms-in-ai/ (Accessed: 20 October 2026).
- Hart, P.E., Nilsson, N.J. and Raphael, B. (1968) 'A Formal Basis for the Heuristic Determination of Minimum Cost Paths', *IEEE Transactions on Systems Science and Cybernetics*, 4(2), pp. 100–107.
- Thompson, T. (2017) *The Perfect Organism: The AI of Alien: Isolation*. Available at: https://www.gamedeveloper.com/design/the-perfect-organism-the-ai-of-alien-isolation (Accessed: 20 October 2026).
- Unity Technologies (2026) *Unity Scripting API*. Available at: https://docs.unity3d.com/ScriptReference/ (Accessed: 11 November 2026).

**Assets**
- Adobe (no date) *Mixamo*: Maw J Laygo and Remy characters and animations. Available at: https://www.mixamo.com (Accessed: 20 November 2026 and 29 December 2026).
- Creepy Cat (2026) *3D Scifi Kit Starter Kit*, Unity Asset Store. Available at: https://assetstore.unity.com/packages/3d/environments/3d-scifi-kit-starter-kit-92152 (Accessed: 20 November 2026).
- 200097 (2024) *Keycard*. [3D model]. Sketchfab. Licensed under CC Attribution. Available at: https://sketchfab.com/3d-models/keycard-1c015fa649064378a5adcb2f9c7917ee (Accessed: 15 December 2026).
- Zambur (2020) *Locker*. [3D model]. Sketchfab. Licensed under CC Attribution. Recoloured blue in Unity. Available at: https://sketchfab.com/3d-models/locker-3ebc5746b7784253bb0ebd151022757b (Accessed: 22 December 2026).

**Use of AI tools**
- Claude (Anthropic) was used as a tutor to explain lecture content and to review my code. It provided the starter player movement script in the first step; all later code was written by me, with Claude explaining concepts and checking my work.