import socket

import pytest

grpc = pytest.importorskip("grpc")


def _unused_port():
    sock = socket.socket()
    sock.bind(("127.0.0.1", 0))
    port = sock.getsockname()[1]
    sock.close()
    return port


def test_generated_protobuf_modules_import():
    from okmr_sim.grpc_server import ensure_proto_path

    ensure_proto_path()
    import remote_control_pb2
    import sensor_streaming_pb2
    import std_pb2

    array = std_pb2.Float32Array()
    array.data.extend([0.0] * 8)
    response = remote_control_pb2.ForceResponse(success=True, pwm=array)
    assert response.success
    assert len(response.pwm.data) == 8
    assert sensor_streaming_pb2.ImuStreamingRequest is not None


def test_grpc_server_loopback():
    from okmr_sim.grpc_server import create_grpc_server, ensure_proto_path

    ensure_proto_path()
    import ping_pb2
    import ping_pb2_grpc
    import remote_control_pb2
    import remote_control_pb2_grpc
    import sensor_streaming_pb2
    import sensor_streaming_pb2_grpc
    import std_pb2
    import tf_pb2_grpc

    imu_messages = []
    depth_messages = []
    dvl_messages = []
    pose_messages = []
    sonar_messages = []
    camera_messages = []
    port = _unused_port()
    server = create_grpc_server(
        "127.0.0.1",
        port,
        lambda: [1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0],
        imu_messages.append,
        depth_messages.append,
        dvl_messages.append,
        20.0,
        pose_callback=pose_messages.append,
        sonar_callback=sonar_messages.append,
        camera_callback=camera_messages.append,
    )
    server.start()
    try:
        channel = grpc.insecure_channel(f"127.0.0.1:{port}")
        grpc.channel_ready_future(channel).result(timeout=2.0)

        ping = ping_pb2_grpc.PingStub(channel).Ping(ping_pb2.PingMsg(value=0), timeout=2.0)
        assert ping.value == 1

        remote = remote_control_pb2_grpc.RemoteControlStub(channel)
        responses = remote.ApplyForce(remote_control_pb2.ForceRequest(address="ogopogo/thruster_force"))
        first = next(iter(responses))
        assert first.success
        assert list(first.pwm.data) == [1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0]
        responses.cancel()

        frames = tf_pb2_grpc.TfStub(channel).StreamAllFrames(std_pb2.Empty())
        with pytest.raises(grpc.FutureTimeoutError):
            frames.result(timeout=0.5)
        frames.cancel()

        sensors = sensor_streaming_pb2_grpc.SensorStreamingStub(channel)
        sensors.StreamImuSensor(iter([sensor_streaming_pb2.ImuStreamingRequest(address="ogopogo/front/imu")]), timeout=2.0)
        sensors.StreamDepthSensor(iter([sensor_streaming_pb2.DepthStreamingRequest(address="ogopogo/depth_raw")]), timeout=2.0)
        sensors.StreamDvlSensor(iter([sensor_streaming_pb2.DvlStreamingRequest(address="ogopogo/dvl_raw")]), timeout=2.0)
        sensors.StreamPoseSensor(iter([sensor_streaming_pb2.PoseStreamingRequest(address="ogopogo/ground_truth_pose")]), timeout=2.0)
        sonar_request = sensor_streaming_pb2.PointCloudStreamingRequest(address="ogopogo/dvl_beams")
        sonar_request.data.points.add(x=0.0, y=0.0, z=-2.0)
        sensors.StreamSonarSensor(iter([sonar_request]), timeout=2.0)
        camera_request = sensor_streaming_pb2.CameraStreamingRequest(address="ogopogo/front/color")
        camera_request.image.width = 1
        camera_request.image.height = 1
        camera_request.image.encoding = "rgb8"
        camera_request.image.step = 3
        camera_request.image.data = b"abc"
        sensors.StreamCameraSensor(iter([camera_request]), timeout=2.0)
        assert len(imu_messages) == 1
        assert len(depth_messages) == 1
        assert len(dvl_messages) == 1
        assert len(pose_messages) == 1
        assert len(sonar_messages) == 1
        assert len(camera_messages) == 1
        assert len(sonar_messages[0].data.points) == 1
        assert camera_messages[0].image.data == b"abc"
    finally:
        server.stop(grace=0.1)
