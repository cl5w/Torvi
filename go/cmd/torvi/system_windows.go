package main

import "errors"

func setSystemProxy(on bool, port int) error {
	if !on {
		return nil
	}
	return errors.New(msg("bu sistemde desteklenmiyor", "not supported on this system"))
}

func installAutostart(port int) error {
	return errors.New(msg("bu sistemde desteklenmiyor", "not supported on this system"))
}
func uninstallAutostart() error { return nil }
func autostartInstalled() bool  { return false }
func findConflicts() []string   { return nil }
