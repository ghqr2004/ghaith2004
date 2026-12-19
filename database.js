window.PortalDB = (function () {
  var DB_KEY = 'cyber_portal_local_db_v2';

  function loadDB() {
    try {
      var raw = localStorage.getItem(DB_KEY);
      if (raw) return JSON.parse(raw);
    } catch (e) {}
    return { users: [], threads: {} };
  }

  function saveDB(db) {
    localStorage.setItem(DB_KEY, JSON.stringify(db));
  }

  function normalizeUsername(u) {
    var clean = String(u || '').trim().toLowerCase().replace(/^@+/, '');
    return clean ? '@' + clean : '';
  }

  function getUsers() {
    return loadDB().users;
  }

  function findUserByUsername(username) {
    var norm = normalizeUsername(username);
    return loadDB().users.find(function (u) { return u.username.toLowerCase() === norm.toLowerCase(); }) || null;
  }

  function findUserByLogin(identifier) {
    var id = String(identifier || '').trim().toLowerCase();
    var asUser = normalizeUsername(id);
    return loadDB().users.find(function (u) {
      return u.email.toLowerCase() === id || u.username.toLowerCase() === asUser;
    }) || null;
  }

  function addUser(userObj) {
    var db = loadDB();
    db.users.push(userObj);
    saveDB(db);
    return userObj;
  }

  function makeThreadKey(u1, u2) {
    var pair = [normalizeUsername(u1), normalizeUsername(u2)].sort();
    return pair[0] + '__' + pair[1];
  }

  function getAllThreads() {
    return loadDB().threads || {};
  }

  function getThreadsForUser(username) {
    var norm = normalizeUsername(username);
    var threads = getAllThreads();
    var list = [];
    Object.keys(threads).forEach(function (key) {
      var parts = key.split('__');
      if (parts.includes(norm)) {
        var peer = parts[0] === norm ? parts[1] : parts[0];
        list.push({ key: key, peer: peer, messages: threads[key] || [] });
      }
    });
    return list;
  }

  function addMessage(threadKey, sender, text) {
    var db = loadDB();
    if (!db.threads[threadKey]) db.threads[threadKey] = [];
    var msg = {
      sender: sender,
      text: text,
      time: new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
    };
    db.threads[threadKey].push(msg);
    saveDB(db);
    return msg;
  }

  function exportAll() {
    return JSON.stringify(loadDB(), null, 2);
  }

  return {
    normalizeUsername: normalizeUsername,
    getUsers: getUsers,
    findUserByUsername: findUserByUsername,
    findUserByLogin: findUserByLogin,
    addUser: addUser,
    makeThreadKey: makeThreadKey,
    getAllThreads: getAllThreads,
    getThreadsForUser: getThreadsForUser,
    addMessage: addMessage,
    exportAll: exportAll
  };
})();
