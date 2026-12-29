# Validation before headset use

- [ ] Confirm editor and package versions with collaborator; run OpenXR Project Validation for Android; no Console compilation errors.
- [ ] Generate scene, press Play; test start, all 10 randomized conditions, ratings, abort; inspect CSV. No other active camera/listener.
- [ ] Build APK and confirm actual stereoscopic rendering, head pose, seated calibration, leg visibility, readable gaze controls. Check reacquisition, focus loss, exit and headset removal. Use a stable seat and supervisor. No imposed camera rotation.
- [ ] Verify audio imports as 48 kHz, mono, PCM/no resampling where possible. Check Quest speakers distinguish bright/dark and up/down at comfortable listening levels; match perceived loudness and naturalness, log device volume and environmental noise. RMS match alone insufficient.
- [ ] Record screen/audio to verify impact timing vs animation, including trial start/end. Check dropped frames, sustained frame rate and DSP clock. Current legs are simple visual proxies, not biomechanical gait.
- [ ] Assess comfort with brief developer-only trials; allow recovery and stop immediately for discomfort. Current speed, 12-s duration and threshold are provisional, not clinically validated safety values. No requirement to complete a session. Add alternate accessible stop method for users with limited head motion.
- [ ] Review informed consent, data retention, ethics and recruitment before human research. Never upload participant records to public GitHub.
- [ ] After testing, commit generated Unity .meta files, scene and actual project settings, package lock. Review Unity license, third-party dependencies and project licensing with collaborator.
