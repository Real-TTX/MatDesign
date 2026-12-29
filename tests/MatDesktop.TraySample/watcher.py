#!/usr/bin/env python3
"""What shows the icons of a Linux desktop, reduced to its name and the one call an icon makes: writes a line for every icon that announces itself.

python3 watcher.py <name in the output>    takes org.kde.StatusNotifierWatcher over from another one, and hands it over to the next
"""
import sys

from gi.repository import Gio, GLib

NAME = "org.kde.StatusNotifierWatcher"
XML = f"""<node><interface name="{NAME}">
  <method name="RegisterStatusNotifierItem"><arg name="service" type="s" direction="in"/></method>
  <property name="IsStatusNotifierHostRegistered" type="b" access="read"/>
</interface></node>"""


def say(text):
    print(f"{sys.argv[1]}: {text}", flush=True)


def called(_bus, _sender, _path, _interface, _method, parameters, invocation):
    say(parameters.unpack()[0])
    invocation.return_value(None)


def start(bus, _name):
    bus.register_object("/StatusNotifierWatcher", Gio.DBusNodeInfo.new_for_xml(XML).interfaces[0], called, lambda *_: GLib.Variant("b", True), None)


Gio.bus_own_name(Gio.BusType.SESSION, NAME, Gio.BusNameOwnerFlags.ALLOW_REPLACEMENT | Gio.BusNameOwnerFlags.REPLACE, start, lambda *_: say("has the name"), lambda *_: say("lost the name"))
GLib.MainLoop().run()
