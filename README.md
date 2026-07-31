# PolySync

**PolySync** is a modular Unity package that converts text into lip-synced avatar animation using a Text-To-Speech pipeline, phoneme processing, viseme mapping, and recorded avatar poses.

It is designed for Unity developers who need to add lip-sync to a 3D character without necessarily working with 3D rigging or facial animation every day.

---

## Documentation

The full documentation is available here:

[Full PolySync Documentation](https://docs.google.com/document/d/1da94n3Bjg78eWEaXsBBqpzUdOAZkHtPyj1pypp6Cj10/edit?usp=sharing)

The documentation contains:

* Use cases and step-by-step setup guides
* Complete settings reference
* Technical architecture
* G2P, TTS, SyncMerger, Viseme Rig, and Animator explanations
* Debugging and configuration tools

---

## Overview

PolySync takes a text input, generates or loads speech audio, converts the text into phonetic information, synchronizes it with audio timing, and applies the corresponding mouth poses to a Unity avatar.

The global pipeline is:

```text
Text Input
├─→ TTS Provider
│   └─→ Audio Clip + Character Timestamps
│
└─→ Language-specific G2P
    └─→ Phone Code Sequence

Phone Code Sequence + Character Timestamps
→ SyncMerger
→ Timed Phoneme List
→ Phone-to-Viseme Normalization
→ VisemeMapper
→ Avatar Poses
→ Lip-synced Talking Avatar
```

---

## Main Features

* Modular lip-sync pipeline
* Live TTS support
* Offline replay mode
* ElevenLabs TTS provider
* ElevenLabs voice importer
* Language-specific G2P engines
* Phone-to-viseme normalization
* Avatar pose recording system
* Blendshape and transform-based poses
* Runtime smoothing and speech-rate adaptation
* High-priority viseme handling for clearer lip closures
* Conversation logging
* Phoneme visualization tools
* Editor setup tools

---

## Target Users

PolySync is mainly intended for:

* Unity developers
* Interactive avatar projects
* Research prototypes
* Dialogue systems
* Virtual characters
* Projects requiring speech-driven facial animation

The package aims to keep the setup accessible, even for users who are not specialized in 3D character rigging.

---

## Compatibility

PolySync was developed with:

```text
Unity 6.3.15
```

Earlier Unity versions have not been tested.

Later Unity versions should work, but compatibility is not guaranteed.

---

## Dependencies

PolySync requires:

* TextMeshPro
* Newtonsoft JSON

---

## Package Scope

PolySync contains both:

* Runtime modules
* Editor tools

Runtime modules handle speech processing, phoneme conversion, synchronization, and animation playback.

Editor tools help with setup, API keys, voice importing, viseme profile creation, generated files, and debug configuration.

---

## Basic Setup

### 1. Configure API Keys

If you want to use ElevenLabs or another live TTS provider, configure your API key from:

```text
Tools > PolySync > API Keys
```

---

### 2. Import ElevenLabs Voices

To fetch ElevenLabs voices and generate local voice assets:

```text
Tools > PolySync > ElevenLabs Voice Importer
```

The generated voice assets can then be assigned to the ElevenLabs TTS provider.

---

### 3. Create a Viseme Profile

Add a `CloneRig` to your avatar root, then collect the avatar meshes and transforms.

Create a `VisemeProfile` from:

```text
Create > PolySync > VisemeProfile
```

Record one pose for each viseme using the avatar’s blendshapes and/or transforms.

---

### 4. Add PolySync to the Scene

Add the main PolySync prefab from:

```text
Tools > PolySync > Add PolySync To Scene
```

Assign:

* the `CloneRig`
* the `VisemeProfile`
* the selected TTS provider
* the desired TTS mode

---

### 5. Play PolySync

PolySync can be triggered from the Inspector or from code.

```csharp
PolySyncPipeline.PolySync(message, emotion, intensity);
```

You can also use a `CloneReply` object:

```csharp
PolySyncPipeline.PolySync(cloneReply);
```

---

## TTS Modes

PolySync supports three TTS modes:

| Mode     | Description                                             |
| -------- | ------------------------------------------------------- |
| `Live`   | Uses a live TTS provider such as ElevenLabs.            |
| `Replay` | Uses an offline audio clip and optional timestamp JSON. |
| `None`   | Runs visual lip-sync without audio generation.          |

---

## Architecture Modules

PolySync is divided into several modules:

| Module                    | Role                                          |
| ------------------------- | --------------------------------------------- |
| `PolySyncPipeline`        | Main orchestration layer.                     |
| `TTS Provider`            | Generates or loads speech audio.              |
| `G2P Engine`              | Converts text into phone codes.               |
| `SyncMerger`              | Aligns phonemes with audio timing.            |
| `PhoneToVisemeNormalizer` | Converts phone codes into universal visemes.  |
| `VisemeProfile`           | Stores avatar-specific poses.                 |
| `VisemeMapper`            | Resolves visemes into avatar rig deformation. |
| `BlendShapeAnimator`      | Plays and smooths the final animation.        |

---

## Debugging Tools

PolySync includes several debug and development tools:

* PolySync project settings
* Debug console logs
* Generated file paths
* API key manager
* Conversation logger
* Phoneme visualizer
* Optional profiling system

Project settings are available from:

```text
Tools > PolySync > Properties
```

---

## Current Status

PolySync is currently under development.

Some features are experimental, including:

* custom dictionary baking
* advanced G2P customization
* replay alignment workflows
* provider extension architecture

The package is designed to be modular, so individual systems can be replaced or extended without rewriting the full pipeline.

---

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

---

## Author

Created by Hadrien Clement.
