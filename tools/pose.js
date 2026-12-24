// render_sua.py가 뷰어 안에서 실행한다. 장면 하나의 자세, 표정, 카메라, 보일 부위를 맞춘다.
window.prepare = s => {
  const a = window.api, T = a.THREE, rad = d => d * Math.PI / 180;
  a.state.blink = false; a.state.gaze = false;
  a.wear('uniform'); a.hair(s.hair || 'A');
  a.state.target = s.expr || {};
  a.pose(s.pose || 'idle');
  for (let i = 0; i < (s.steps || 120); i++) a.step(1 / 60);
  for (const [n, [x, y, z]] of Object.entries(s.bones || {})) {
    if (!a.bones[n]) throw new Error('no bone ' + n);
    a.bones[n].quaternion.multiply(new T.Quaternion().setFromEuler(new T.Euler(rad(x), rad(y), rad(z))));
  }
  a.scene.updateMatrixWorld(true); a.vrm.nodeConstraintManager?.update();
  const names = [];
  a.scene.traverse(o => { if (o.isMesh) { names.push(o.name); if (s.only) { o.userData.was ??= o.visible; o.visible = o.userData.was && s.only.some(n => o.name.startsWith(n)); } else if (o.userData.was !== undefined) o.visible = o.userData.was; } });
  a.resize();
  const [x, y, z, h, az, el] = s.cam, c = a.camera, d = h / 2 / Math.tan(rad(c.fov) / 2);
  a.ctl.target.set(x, y, z);
  c.position.set(x + Math.sin(rad(az)) * Math.cos(rad(el)) * d, y + Math.sin(rad(el)) * d, z + Math.cos(rad(az)) * Math.cos(rad(el)) * d);
  c.lookAt(a.ctl.target); c.updateMatrixWorld();
  return s.list ? names.join(',') + ' | ' + Object.keys(a.bones).filter(n => !/Hair|Skirt|Bangs/.test(n)).join(',') : null;
};
