"""Minimal MARUS-compatible gRPC server used by the Unity simulator."""

import os
import sys
import time

# MARUS ships pre-3.19-style generated protobuf Python. The apt python3-protobuf 4.x package
# can still load those files with the fast cpp implementation; protobuf 5+ cannot. Prefer the
# apt package explicitly because development images may also carry a newer pip-installed copy
# in /usr/local, and the pure-Python fallback caps camera streams well below the target rate.
_apt_dist_packages = "/usr/lib/python3/dist-packages"
if os.path.isdir(os.path.join(_apt_dist_packages, "google", "protobuf")):
    sys.path.insert(0, _apt_dist_packages)
try:
    from importlib.metadata import version as _package_version

    _protobuf_major = int(_package_version("protobuf").split(".", 1)[0])
except Exception:
    _protobuf_major = 0
if _protobuf_major >= 5:
    os.environ.setdefault("PROTOCOL_BUFFERS_PYTHON_IMPLEMENTATION", "python")
from concurrent import futures

MAX_MESSAGE_LENGTH = 100 * 1024 * 1024


def ensure_proto_path():
    proto_dir = os.path.join(os.path.dirname(__file__), "marus2_proto")
    if proto_dir not in sys.path:
        sys.path.insert(0, proto_dir)
    return proto_dir


ensure_proto_path()

try:
    import grpc
    import ping_pb2
    import ping_pb2_grpc
    import remote_control_pb2
    import remote_control_pb2_grpc
    import sensor_streaming_pb2_grpc
    import std_pb2
    import tf_pb2_grpc
except ImportError as exc:  # pragma: no cover - depends on ROS system packages
    raise RuntimeError(
        "okmr_sim requires python3-grpcio and python3-protobuf. "
        "Install the ROS package dependencies with rosdep before launching."
    ) from exc


class PingService(ping_pb2_grpc.PingServicer):
    def Ping(self, request, context):
        response = ping_pb2.PingMsg()
        response.value = 1
        return response


class SensorStreamingService(sensor_streaming_pb2_grpc.SensorStreamingServicer):
    def __init__(
        self,
        imu_callback=None,
        depth_callback=None,
        dvl_callback=None,
        pose_callback=None,
        sonar_callback=None,
        camera_callback=None,
    ):
        self._imu_callback = imu_callback
        self._depth_callback = depth_callback
        self._dvl_callback = dvl_callback
        self._pose_callback = pose_callback
        self._sonar_callback = sonar_callback
        self._camera_callback = camera_callback

    def StreamImuSensor(self, request_iterator, context):
        for request in request_iterator:
            if self._imu_callback is not None:
                self._imu_callback(request)
        return std_pb2.Empty()

    def StreamDepthSensor(self, request_iterator, context):
        for request in request_iterator:
            if self._depth_callback is not None:
                self._depth_callback(request)
        return std_pb2.Empty()

    def StreamDvlSensor(self, request_iterator, context):
        for request in request_iterator:
            if self._dvl_callback is not None:
                self._dvl_callback(request)
        return std_pb2.Empty()

    def StreamPoseSensor(self, request_iterator, context):
        for request in request_iterator:
            if self._pose_callback is not None:
                self._pose_callback(request)
        return std_pb2.Empty()

    def StreamSonarSensor(self, request_iterator, context):
        for request in request_iterator:
            if self._sonar_callback is not None:
                self._sonar_callback(request)
        return std_pb2.Empty()

    def StreamCameraSensor(self, request_iterator, context):
        for request in request_iterator:
            if self._camera_callback is not None:
                self._camera_callback(request)
        return std_pb2.Empty()


class RemoteControlService(remote_control_pb2_grpc.RemoteControlServicer):
    def __init__(self, command_provider, rate_hz=50.0):
        self._command_provider = command_provider
        self._period = 1.0 / max(1.0, float(rate_hz))

    def ApplyForce(self, request, context):
        while context.is_active():
            forces = self._command_provider()
            array = std_pb2.Float32Array()
            array.data.extend(float(value) for value in forces)
            yield remote_control_pb2.ForceResponse(success=True, pwm=array)
            time.sleep(self._period)


class TfService(tf_pb2_grpc.TfServicer):
    """Keeps MARUS's TF frame stream open without sending frames.

    Unity's TfHandler reopens StreamAllFrames every rendered frame when the call fails,
    which floods the Unity console. ROS static transforms stay the source of the TF tree.
    """

    def StreamAllFrames(self, request, context):
        while context.is_active():
            time.sleep(0.2)
        return
        yield  # pragma: no cover - marks this method as a response generator


def create_grpc_server(
    bind_address,
    port,
    command_provider,
    imu_callback,
    depth_callback,
    dvl_callback,
    remote_rate_hz,
    pose_callback=None,
    sonar_callback=None,
    camera_callback=None,
):
    server = grpc.server(
        futures.ThreadPoolExecutor(max_workers=64),
        options=[
            ("grpc.max_send_message_length", MAX_MESSAGE_LENGTH),
            ("grpc.max_receive_message_length", MAX_MESSAGE_LENGTH),
        ],
    )
    ping_pb2_grpc.add_PingServicer_to_server(PingService(), server)
    sensor_streaming_pb2_grpc.add_SensorStreamingServicer_to_server(
        SensorStreamingService(
            imu_callback,
            depth_callback,
            dvl_callback,
            pose_callback,
            sonar_callback,
            camera_callback,
        ),
        server
    )
    remote_control_pb2_grpc.add_RemoteControlServicer_to_server(
        RemoteControlService(command_provider, remote_rate_hz), server
    )
    tf_pb2_grpc.add_TfServicer_to_server(TfService(), server)
    bound_port = server.add_insecure_port(f"{bind_address}:{int(port)}")
    if bound_port == 0:
        raise RuntimeError(f"Could not bind gRPC server to {bind_address}:{int(port)}")
    return server
