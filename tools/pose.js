// render_sua.py가 뷰어 안에서 실행한다. 장면 하나의 자세, 표정, 카메라, 보일 부위를 맞춘다.
// 머리카락은 고개를 돌리기 전에 가슴 양옆으로 내려온 모양을 기억했다가, 돌린 뒤에 그 위치로 되돌린다.
// 그러지 않으면 고개와 함께 통째로 돌아 옷을 파고들거나 넥타이를 가린다.
const hanging = a => ['Side_L', 'Side_R', 'Back_L2', 'Back_L1', 'Back_C', 'Back_R1', 'Back_R2'].map(n => {
  const chain = [1, 2, 3, 4].map(i => a.bones[`Hair${n}_${i}`]), joints = [...chain, chain[3].children[0]];
  return { chain, joints, at: joints.map(b => b.getWorldPosition(new a.THREE.Vector3())), turn: chain.map(b => b.getWorldQuaternion(new a.THREE.Quaternion())) };
});
// 뷰어가 뼈의 행렬을 자동으로 갱신하지 않으므로 updateMatrix를 직접 부른다.
const tidy = (a, locks) => {
  const T = a.THREE, p = new T.Vector3(), q = new T.Vector3(), turn = new T.Quaternion(), up = new T.Quaternion();
  for (const { chain, joints, at, turn: was } of locks) chain.forEach((b, i) => {
    b.getWorldQuaternion(turn).slerp(was[i], i ? 1 : .5);      // 뿌리는 고개를 반쯤 따라간다
    b.quaternion.copy(b.parent.getWorldQuaternion(up).invert().multiply(turn)); b.updateMatrix(); b.updateMatrixWorld(true);
    b.getWorldPosition(p); joints[i + 1].getWorldPosition(q).sub(p).normalize();
    turn.premultiply(new T.Quaternion().setFromUnitVectors(q.clone(), at[i + 1].clone().sub(p).normalize()));
    b.quaternion.copy(b.parent.getWorldQuaternion(up).invert().multiply(turn)); b.updateMatrix(); b.updateMatrixWorld(true);
  });
};

window.prepare = s => {
  const a = window.api, T = a.THREE, rad = d => d * Math.PI / 180;
  a.state.blink = false; a.state.gaze = false;
  a.wear('uniform'); a.hair(s.hair || 'A');
  a.state.target = s.expr || {};
  a.pose(s.pose || 'idle');
  for (let i = 0; i < (s.steps || 120); i++) a.step(1 / 60);
  a.scene.updateMatrixWorld(true);
  const locks = hanging(a);
  for (const [n, [x, y, z]] of Object.entries(s.bones || {})) {
    if (!a.bones[n]) throw new Error('no bone ' + n);
    a.bones[n].quaternion.multiply(new T.Quaternion().setFromEuler(new T.Euler(rad(x), rad(y), rad(z))));
  }
  a.scene.updateMatrixWorld(true); a.vrm.nodeConstraintManager?.update();
  if (s.bones) tidy(a, locks);
  const names = [];
  a.scene.traverse(o => { if (o.isMesh) { names.push(o.name); if (s.only) { o.userData.was ??= o.visible; o.visible = o.userData.was && s.only.some(n => o.name.startsWith(n)); } else if (o.userData.was !== undefined) o.visible = o.userData.was; } });
  a.resize();
  const [x, y, z, h, az, el] = s.cam, c = a.camera, d = h / 2 / Math.tan(rad(c.fov) / 2);
  a.ctl.target.set(x, y, z);
  c.position.set(x + Math.sin(rad(az)) * Math.cos(rad(el)) * d, y + Math.sin(rad(el)) * d, z + Math.cos(rad(az)) * Math.cos(rad(el)) * d);
  c.lookAt(a.ctl.target); c.updateMatrixWorld();
  return s.list ? names.join(',') + ' | ' + Object.keys(a.bones).filter(n => !/Hair|Skirt|Bangs/.test(n)).join(',') : null;
};
