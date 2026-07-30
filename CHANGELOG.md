# Changelog
All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).
## [0.1.1] - 2026-07-30

### Added

VisemeShuffling component for runtime remapping of universal visemes during specific time windows.
Inline tag syntax for marking words to shuffle directly in input text using `<r word />` and `<r strength=0.5 word />`.
PolySyncTagParser for stripping inline tags from input text before TTS and G2P processing, while preserving tagged word metadata.
Can be used for futur tags.
Four shuffle modes: All, VowelsOnly, ConsonantsOnly, and Test.
Deterministic randomization using a fixed integer seed to guarantee reproducible remapping across participants.
Vowel-to-vowel and consonant-to-consonant category enforcement — cross-category remapping is never applied.
U_UNROUNDED automatic mirroring of U_ROUND shuffle result.
SIL exclusion from shuffle pool and targets.
Test mode forcing all eligible visemes to O_ROUND for setup verification.
Time window calculation from ElevenLabs character timestamps in both Live and Replay TTS modes.
Fallback window calculation from aligned phoneme durations when timestamp data is unavailable.
LastShuffleLog debug field displaying applied SOURCE→TARGET remappings in the Inspector.

### Fixed

Viseme Shuffling window timing in Replay mode now uses wall-clock time relative to audio start instead of AudioSource.time, which was unreliable on short clips.
Timestamp data for shuffling now read directly from TTSResult.timestamps in both Live and Replay modes, removing dependency on alignmentJson being populated.
Renamed "ElevenlabsTimestampsJsons" to "TtsTimestampsJsons" as it correspond more on what it is, and avoid confusion on 'only' elevenlabs json being accepted, which is not how it works.

## [0.1.0] - 2026-06-19

### This is the first release of *PolySync*.


Initial PolySync package structure.
Main PolySyncPipeline orchestration system.
Live, Replay, and None TTS modes.
ElevenLabs TTS provider.
ElevenLabs voice importer.
API key manager using environment variables.
Replay TTS provider with offline audio support.
Optional timestamp JSON support for replay mode.
TTS result saving system for generated audio, alignment JSON, and metadata.
Language-specific G2P system.
English G2P engine.
French G2P engine.
Japanese G2P engine.
Dictionary-based G2P support using baked CMUDictSO assets.
Experimental dictionary baker.
SyncMerger system for aligning phoneme queues with TTS timestamps.
Phone-code to universal-viseme normalization layer.
CloneRig system for collecting avatar meshes, blendshapes, and transforms.
VisemeProfile ScriptableObject for recording avatar-specific viseme poses.
VisemeMapper runtime system for resolving visemes into avatar poses.
Blendshape and transform-based pose animation support.
BlendShapeAnimator with smoothing, amplitude control, speech-rate adaptation, silence handling, long phoneme decay, and priority viseme protection.
Runtime intensity support.
Phoneme visualizer using TextMeshPro.
Conversation logger.
PolySync project settings.
Debug console logging system.
Configurable generated data, cache, voice asset, and log paths.
Optional profiling system.
Known Limitations
Unity versions below 6.3.15 have not been tested.
Later Unity versions should work, but compatibility is not guaranteed.
Custom dictionary baking is experimental.
French alignment currently uses the same word-based strategy as English.
Emotion is currently a placeholder parameter in the pipeline.
Some avatar pose quality depends on the accuracy of the recorded VisemeProfile.
External TTS providers other than ElevenLabs require custom provider implementation.
Dependencies
TextMeshPro
Newtonsoft JSON
