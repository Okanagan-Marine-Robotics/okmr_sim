# Third-party notices

This package vendors selected parts of MARUS 2.0 and its generated protobuf code.
MARUS is developed by the Laboratory for Underwater Systems and Technologies (LABUST)
and distributed under the Apache License, Version 2.0.

The vendored upstream revisions are:

| Component | Upstream | Revision |
| --- | --- | --- |
| `unity/OgopogoSim/Packages/com.marus2.core` | `MARUSimulator/marus2-core` | `d1497055e22e7f97605d997ab50c07c901b016e8` |
| `unity/OgopogoSim/Packages/com.marus2.sensors` | `MARUSimulator/marus2-sensors` | `c88714d750d0b0d99dcfde77694ec5f37d407ec5` |
| `unity/OgopogoSim/Packages/com.labust.marus2.sensors-grpc` | `MARUSimulator/marus2-sensors-grpc` | `485146512c8011a1586570d635e8f240ee43f667` |
| `unity/OgopogoSim/Packages/com.marus2.proto` | `MARUSimulator/marus2-proto`, `csharp` branch | `5fcfe23de68c50ed4b74d1900875824e97df7221` |
| `okmr_sim/marus2_proto` | `MARUSimulator/marus2-proto`, `python` branch | `ba41c776f845365f9f09edbb291eb658206bfba3` |

The generated-code branches of `marus2-proto` do not carry their own license file.
A copy of the Apache-2.0 license from the upstream repository's `main` branch is included
next to the vendored generated code.

MARUS core bundles MathNet.Numerics under `Plugins/MathNet`. MathNet.Numerics is itself
open-source software; consult the upstream MathNet project for its license text if that
component is redistributed independently.

No MARUS example scenes, boats, island terrain, or art assets are vendored here.
