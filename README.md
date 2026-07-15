# MCTS Card Game

A turn-based card game where you face off against a computer opponent. Built to test the Monte Carlo Tree Search (MCTS) algorithm.

![Gameplay Demo](Demo.gif)

## Running the Project

- **Windows Executable:** Run the precompiled `CardGameMCTS.exe` directly.
- **From Source:** Open and run the project using **Godot 4.5**.

## Game Rules

### Win Condition
- Both players start with **3 Life Points**.
- Eliminating an opponent's creature (reducing its HP to 0) deducts **1 Life Point** from that player.
- The match ends when a player reaches 0 Life Points.

### Decks & Hands
- **Symmetric Setup:** Both players use identical 20-card decks.
- **Shuffle:** Decks are shuffled at initialization so every match plays out differently.
- **Hands:** Players draw cards from their deck into their hand, where only they can see them until played.

## Card Structure

Cards are divided into **Creatures** (placed on the board) and **Spells** (one-time immediate effects).


### Creature

* **Play Cost:** 1–3 Mana to place creature on the board
* **Hit Points (HP):** Creature is removed from the board at 0
* **Ability Cost:** 1–3 Mana to trigger the ability

### Spell

* **Play Cost:** 1–3 Mana to play a spell

## MCTS Evaluation

The MCTS agent evaluates moves using terminal win/loss outcomes from simulated playouts. Moves with higher win rates are visited more often during tree traversal to find strong moves over many iterations.
