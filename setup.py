from glob import glob
import os

from setuptools import find_packages, setup

package_name = "okmr_sim"

setup(
    name=package_name,
    version="0.2.0",
    packages=find_packages(exclude=["test"]),
    data_files=[
        ("share/ament_index/resource_index/packages", ["resource/" + package_name]),
        ("share/" + package_name, ["package.xml"]),
        (
            os.path.join("share", package_name, "launch"),
            glob(os.path.join("launch", "*launch.[pxy][yma]*")),
        ),
    ],
    install_requires=["setuptools"],
    zip_safe=True,
    maintainer="eryk",
    maintainer_email="erykhalicki0@gmail.com",
    description="Unity-based underwater simulator bridge for the Ogopogo stack.",
    license="Apache-2.0",
    tests_require=["pytest"],
    entry_points={
        "console_scripts": [
            "sim_node = okmr_sim.sim_node:main",
        ],
    },
)
