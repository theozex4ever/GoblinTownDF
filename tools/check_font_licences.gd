extends SceneTree

func _initialize():
	var failed := false
	for path in OS.get_cmdline_user_args():
		var packed := "res://art/fonts/" + path.get_file()
		if not FileAccess.file_exists(packed) or FileAccess.get_sha256(packed) != FileAccess.get_sha256(path):
			printerr("Missing or changed font licence: ", packed)
			failed = true
	quit(1 if failed else 0)
