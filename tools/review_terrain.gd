extends SceneTree

# The ground as the player sees it: the follow camera's height and field of view round Hoshikawa and Komorebi, on the coast and round its capes, at the
# river's mouth, along the Old Relay Road, in Cedar Pass, at thirty-two places in Tunnel Mountain and ten round the station's outside, then a look
# straight down and the valley from above.
# Usage: $GODOT_MONO --path . --script res://tools/review_terrain.gd [-- --out=subdir] [--only=name,name]
func _initialize():
	call_deferred("review")

func review():
	var out="res://artifacts/terrain"
	var only=[]
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--out="): out+="/"+arg.substr(6)
		if arg.begins_with("--only="): only=arg.substr(7).split(",")
	DirAccess.make_dir_recursive_absolute(out)
	var game=load("res://scenes/Main.tscn").instantiate()
	root.add_child(game)
	game.call("Start")
	Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
	for i in range(15): await process_frame
	game.set_process(false)
	for node in game.get_children():
		if node is CharacterBody3D: node.set_physics_process(false)
		if node is AudioStreamPlayer: node.stop()
		if node is CanvasLayer: node.visible=false
	var camera=game.find_children("*","Camera3D",true,false)[0]
	camera.reparent(game)
	camera.far=400
	camera.fov=59
	# name, Mio (x, z), the way she looks (x, z), camera back, camera up, how far ahead of her it aims
	var views=[
		["square",Vector2(1,29),Vector2(-.2,-1),6.5,2.6,4.0],
		["street",Vector2(1.5,6),Vector2(0,1),6.5,2.4,5.0],
		["lawn",Vector2(-32,47),Vector2(1,-.35),6.5,2.4,5.0],
		["paddies",Vector2(22.5,42),Vector2(.5,-1),6.5,2.8,6.0],
		["riverbank",Vector2(40,1),Vector2(-1,-.5),6.5,2.6,5.0],
		["meadow",Vector2(-44,30),Vector2(.3,-1),7.5,2.6,8.0],
		["hillside",Vector2(-48,0),Vector2(-.3,-1),7.5,2.8,6.0],
		["road-north",Vector2(-2.2,-22),Vector2(0,-1),7.5,2.6,10.0],
		["footpath",Vector2(8,15),Vector2(1,0),6.0,2.4,5.0],
		["komorebi",Vector2(1,-243),Vector2(.25,-1),6.0,2.2,6.0],
		["relay-switchback",Vector2(40,-32.8),Vector2(1,-.35),7.0,2.8,7.0],
		["relay-high-road",Vector2(28,-72),Vector2(0,-1),7.5,2.8,9.0],
		["relay-forest",Vector2(-9,-44),Vector2(-.3,-1),7.5,2.8,8.0],
		["relay-quarry",Vector2(-24,-126),Vector2(-1,-.7),7.0,2.8,6.0],
		["relay-plaza",Vector2(2,-152),Vector2(0,-1),7.5,3.0,9.0],
		["beach",Vector2(-70,50),Vector2(-.7,.7),7.5,2.8,9.0],
		["river-mouth",Vector2(-52,3),Vector2(-1,-.4),7.5,2.8,9.0],
		["cape",Vector2(-68,47),Vector2(-.35,.94),5.5,2.4,8.0],
		["cape-north",Vector2(-69,43),Vector2(-.5,-.87),7.5,2.8,9.0],
		["south-shore",Vector2(-46,85),Vector2(-.93,.36),7.5,2.8,9.0],
		["south-cape",Vector2(-40,85),Vector2(.9,.44),7.5,2.8,9.0],
		["coast-air",Vector2(-74,64),Vector2(-.6,.8),36.0,24.0,0.0],
		["cedar-pass",Vector2(-2,-194),Vector2(0,-1),7.5,2.8,9.0],
		["cedar-overlook",Vector2(20,-224),Vector2(1,-.25),7.0,2.8,7.0],
		["court",Vector2(100,-161),Vector2(-.5,.87),7.0,2.8,7.0],
		["maze-wash",Vector2(75,-172),Vector2(0,1),7.0,2.8,8.0],
		["maze-pass-road",Vector2(138,-153.3),Vector2(1,-.27),7.0,2.8,8.0],
		["maze-gorge",Vector2(214,-99),Vector2(1,0),7.0,2.8,8.0],
		["maze-sawmill",Vector2(222,-56),Vector2(1,0),7.0,2.8,8.0],
		["maze-row",Vector2(218,-131),Vector2(1,0),7.0,2.8,8.0],
		["maze-halt",Vector2(230,-169.5),Vector2(1,0),7.0,2.8,8.0],
		["maze-rim-way",Vector2(304,-234),Vector2(.6,-.75),7.0,2.8,8.0],
		["maze-signal-yard",Vector2(104,-176),Vector2(1,0),7.0,2.8,8.0],
		["maze-pit",Vector2(78,-128),Vector2(0.3,0.95),7.0,2.8,8.0],
		["maze-narrows",Vector2(92,-104.5),Vector2(0.83,0.55),7.0,2.8,8.0],
		["maze-canyon",Vector2(142,-100),Vector2(0.9,-0.4),7.0,2.8,8.0],
		["maze-catwalk",Vector2(148,-110.8),Vector2(-0.83,0.55),7.0,2.8,8.0],
		["maze-hairpin",Vector2(145,-117.5),Vector2(0.8,-0.6),7.0,2.8,8.0],
		["maze-bell-ledge",Vector2(116,-143),Vector2(-0.9,0.45),7.0,2.8,8.0],
		["maze-crossing",Vector2(173,-164),Vector2(1,0),7.0,2.8,8.0],
		["maze-goat-ledge",Vector2(203,-130.5),Vector2(-0.97,0.26),7.0,2.8,8.0],
		["maze-kilns",Vector2(266,-30),Vector2(1,0),7.0,2.8,8.0],
		["maze-fields",Vector2(310,-58),Vector2(0.77,-0.64),7.0,2.8,8.0],
		["maze-bench",Vector2(288.5,-146),Vector2(0.09,1),7.0,2.8,8.0],
		["maze-drying-yard",Vector2(298.5,-129),Vector2(0,1),7.0,2.8,8.0],
		["maze-overlook",Vector2(335.5,-126),Vector2(0,1),7.0,2.8,8.0],
		["maze-shelf",Vector2(324.5,-159),Vector2(0.3,0.95),7.0,2.8,8.0],
		["maze-mast",Vector2(318.5,-161),Vector2(0.55,-0.83),7.0,2.8,8.0],
		["maze-ridge",Vector2(315,-170),Vector2(-0.45,-0.9),7.0,2.8,8.0],
		["maze-signalman",Vector2(284,-199),Vector2(-0.99,-0.11),7.0,2.8,8.0],
		["maze-ropeway",Vector2(322,-258),Vector2(1,0),7.0,2.8,8.0],
		["maze-jizo",Vector2(232,-254),Vector2(1,0),7.0,2.8,8.0],
		["maze-charcoal",Vector2(218,-228),Vector2(1,0),7.0,2.8,8.0],
		["maze-long-ledge",Vector2(180,-194),Vector2(-1,0.03),7.0,2.8,8.0],
		["maze-east-yard",Vector2(347,-172),Vector2(1,0),7.0,2.8,8.0],
		["maze-shelf-lower",Vector2(343.5,-115.5),Vector2(-0.05,-1),7.0,2.8,8.0],
		["forecourt",Vector2(512,-74),Vector2(.3,-1),7.0,2.8,7.0],
		["station-portal",Vector2(389,-151),Vector2(1,-.3),7.0,2.8,9.0],
		["station-old-line",Vector2(406,-159),Vector2(.9,-.35),7.0,2.8,9.0],
		["station-lineman",Vector2(386,-121),Vector2(-.66,.75),6.0,2.8,8.0],
		["station-lineman-foot",Vector2(418,-72),Vector2(1,.2),7.0,2.8,9.0],
		["station-arcade",Vector2(452,-33.5),Vector2(1,0),7.0,2.8,9.0],
		["station-service-road",Vector2(548,-76),Vector2(.6,-.8),7.0,2.8,9.0],
		["station-depot-road",Vector2(598,-64),Vector2(.55,-.8),7.0,2.8,9.0],
		["station-yard",Vector2(604,-145.5),Vector2(-1,.1),7.0,2.8,9.0],
		["station-air",Vector2(508,-64),Vector2(.2,-1),70.0,60.0,0.0],
		["down",Vector2(-30,44),Vector2(0,-1),.01,16.0,0.0],
		["valley",Vector2(0,31),Vector2(-.75,.84),42.0,26.0,0.0]]
	var names=views.map(func(v): return v[0])
	for name in only:
		if not names.has(name):
			push_error("TERRAIN_REVIEW_UNKNOWN "+name)
			quit(1)
			return
	var mio=game.get_node("Mio")
	for view in views:
		if only.size()>0 and not only.has(view[0]): continue
		var at=view[1]
		var hit=game.get_world_3d().direct_space_state.intersect_ray(PhysicsRayQueryParameters3D.create(Vector3(at.x,200,at.y),Vector3(at.x,-60,at.y),1))
		mio.position=hit.position+Vector3(0,.1,0)
		mio.velocity=Vector3.ZERO
		var way=Vector3(view[2].x,0,view[2].y).normalized()
		mio.rotation.y=atan2(-way.x,-way.z)
		mio.set_physics_process(true)
		for i in range(40): await physics_frame
		mio.set_physics_process(false)
		camera.position=mio.position-way*view[3]+Vector3(0,view[4],0)
		camera.look_at(mio.position+Vector3(0,1.1,0)+way*view[5])
		for i in range(5): await process_frame
		RenderingServer.force_draw()
		assert(root.get_texture().get_image().save_png(out+"/"+view[0]+".png")==OK)
		print("TERRAIN_CAPTURE ",view[0])
	print("TERRAIN_REVIEW_OK")
	quit()
