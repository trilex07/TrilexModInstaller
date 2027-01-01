# Ski Jumping TX 0.9.2.2 and installer 1.1.37

The owner tested the game and approved publishing it with both installers on 1 January 2027.

Order: the game release (`publish.sh game`), then both installers (`publish.sh installers`), then a remote installation test, then the update channel `ski-tx-feed`.

`artifacts/ski0921/build.py` builds and bundles both installers on top of the live release that `pobierz.py` mirrors. `publish.sh` stops when the latest release or the update channel has moved. In that case mirror the new release, merge its tag, rebuild and sign again.

The game archives, the update patch and the signed channel file are in `D:/skoki-robocze/wydanie-0922`.
