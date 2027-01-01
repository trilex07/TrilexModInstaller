# Ski Jumping TX 0.9.2.2 and installer 1.1.37

This local branch combines 834d60e with the released eye tracking catalog. The original ski release and its test gate remain intact. Wait for the owner's headset or monitor test approval before publishing Ski Jumping TX.

Use the signed installer assets in D:/projekty/gaze-0101/release/ski-1.1.37 and the notes in docs/releases/installer-1.1.37.md. They contain the original 1.1.37 executable, standalone ski setup, Toolkit version UI and updated VR packages. The game archives, delta and feed remain under D:/skijumping/Builds/TX-450/QA/V100/Wydanie0922.

The previous build.py and publish.sh are historical scripts pointing to the old checkout and old release. Do not run them for this bundle. Check the latest release and ski-tx-feed before publishing. If either has moved, rebuild on the newer release. This bundle expects installer-1.1.36-kf3-20270101 (Killing Floor 3 0.3.8, Darkness II 1.1.12) and feed 8a561a4e220502b58db879dce3714edce61d93a4.

Verify SHA256SUMS.txt before use. Publish the game first and both installers second. Verify the remote installation before moving the feed.
