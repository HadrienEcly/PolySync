# Changelog
All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).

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
