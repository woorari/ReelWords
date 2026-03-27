# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**ReelWords** is a Unity 6 2D word game inspired by slot machines. Engine version: **6.0.4.0f1** (Unity 6).

## Game Design

- **6 reels**, each containing a fixed (non-random) sequence of characters
- A reel **only spins when the player uses its letter** in a guess; unused reels stay put
- **Turn-based** gameplay with an optional timer mode
- Words are validated using a **trie data structure**
- Each letter has a point value; final score is based on the guessed word

## Development Workflow

**Opening the project**: Open the root folder in Unity Hub or Unity Editor 6.0.4.0f1. Unity will auto-import packages and assets on first open.

**Running the game**: Open `Assets/Scenes/SampleScene.unity`, then press Play in the Unity Editor.

**Running tests**: Window → Testing → Test Runner (Unity Test Framework 1.6.0 is installed).

**Package management**: Unity Package Manager (UPM). Dependencies are in `Packages/manifest.json`. Add/update packages via Unity Editor → Window → Package Manager.

## Architecture

**Rendering**: Universal Render Pipeline (URP 17.4.0) with 2D renderer (`Assets/Settings/Renderer2D.asset`). New scenes should use the URP 2D scene template at `Assets/Settings/Scenes/URP2DSceneTemplate.unity`.

**Input**: Modern Input System (1.19.0). Input actions are defined in `Assets/InputSystem_Actions.inputactions`.

**Key 2D packages available**:
- 2D Animation (14.0.3) — skeletal/sprite animation
- 2D Aseprite Import (4.0.1) — pixel art sprite sheets
- 2D PSD Import (13.0.2) — Photoshop layered file import
- 2D Tilemap + Tilemap Extras — tile-based level design
- 2D Sprite Shape — procedural curved terrain/shapes

**UI**: Unity UI Toolkit / uGUI (2.0.0).

**Scripting backend**: Mono (default Unity). IDE integrations for Rider and Visual Studio are included.

## Project Settings

- Default resolution: 1920×1080
- Serialization: Force Text (YAML) — all assets are human-readable
- Asset pipeline: v2
