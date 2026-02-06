const DB_NAME = "kokenz.offline";
const DB_VERSION = 1;
const PROFILE_STORE = "profiles";
const ACTIVE_STORE = "activeProfile";
const COMMAND_STORE = "commands";

let dbPromise;

function openDb() {
    if (dbPromise) {
        return dbPromise;
    }

    dbPromise = new Promise((resolve, reject) => {
        const request = indexedDB.open(DB_NAME, DB_VERSION);

        request.onupgradeneeded = () => {
            const db = request.result;
            if (!db.objectStoreNames.contains(PROFILE_STORE)) {
                db.createObjectStore(PROFILE_STORE, { keyPath: "Id" });
            }

            if (!db.objectStoreNames.contains(ACTIVE_STORE)) {
                db.createObjectStore(ACTIVE_STORE, { keyPath: "Key" });
            }

            if (!db.objectStoreNames.contains(COMMAND_STORE)) {
                const store = db.createObjectStore(COMMAND_STORE, { keyPath: "Id" });
                store.createIndex("Status", "Status", { unique: false });
                store.createIndex("CreatedOn", "CreatedOn", { unique: false });
            }
        };

        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error);
    });

    return dbPromise;
}

function transactionPromise(transaction, value) {
    return new Promise((resolve, reject) => {
        transaction.oncomplete = () => resolve(value);
        transaction.onerror = () => reject(transaction.error);
        transaction.onabort = () => reject(transaction.error);
    });
}

export async function getProfiles() {
    const db = await openDb();
    const transaction = db.transaction(PROFILE_STORE, "readonly");
    const store = transaction.objectStore(PROFILE_STORE);
    const request = store.getAll();
    const result = await new Promise((resolve, reject) => {
        request.onsuccess = () => resolve(request.result || []);
        request.onerror = () => reject(request.error);
    });
    await transactionPromise(transaction, null);
    return result;
}

export async function upsertProfiles(profiles) {
    if (!profiles) {
        return;
    }

    const db = await openDb();
    const transaction = db.transaction(PROFILE_STORE, "readwrite");
    const store = transaction.objectStore(PROFILE_STORE);
    for (const profile of profiles) {
        store.put(profile);
    }

    await transactionPromise(transaction, null);
}

export async function upsertProfile(profile) {
    const db = await openDb();
    const transaction = db.transaction(PROFILE_STORE, "readwrite");
    const store = transaction.objectStore(PROFILE_STORE);
    store.put(profile);
    await transactionPromise(transaction, null);
}

export async function removeProfile(profileId) {
    const db = await openDb();
    const transaction = db.transaction(PROFILE_STORE, "readwrite");
    const store = transaction.objectStore(PROFILE_STORE);
    store.delete(profileId);
    await transactionPromise(transaction, null);
}

export async function getActiveProfileId() {
    const db = await openDb();
    const transaction = db.transaction(ACTIVE_STORE, "readonly");
    const store = transaction.objectStore(ACTIVE_STORE);
    const request = store.get("current");
    const result = await new Promise((resolve, reject) => {
        request.onsuccess = () => resolve(request.result ? request.result.ProfileId : null);
        request.onerror = () => reject(request.error);
    });
    await transactionPromise(transaction, null);
    return result;
}

export async function setActiveProfile(profileId, selectedOn) {
    const db = await openDb();
    const transaction = db.transaction(ACTIVE_STORE, "readwrite");
    const store = transaction.objectStore(ACTIVE_STORE);
    store.put({ Key: "current", ProfileId: profileId, SelectedOn: selectedOn });
    await transactionPromise(transaction, null);
}

export async function addCommand(command) {
    const db = await openDb();
    const transaction = db.transaction(COMMAND_STORE, "readwrite");
    const store = transaction.objectStore(COMMAND_STORE);
    store.put(command);
    await transactionPromise(transaction, null);
}

export async function getPendingCommands(maxCount) {
    const db = await openDb();
    const transaction = db.transaction(COMMAND_STORE, "readonly");
    const store = transaction.objectStore(COMMAND_STORE);
    const index = store.index("Status");
    const request = index.getAll(IDBKeyRange.only(0), maxCount);
    const result = await new Promise((resolve, reject) => {
        request.onsuccess = () => resolve(request.result || []);
        request.onerror = () => reject(request.error);
    });
    await transactionPromise(transaction, null);
    return result;
}

export async function updateCommand(command) {
    const db = await openDb();
    const transaction = db.transaction(COMMAND_STORE, "readwrite");
    const store = transaction.objectStore(COMMAND_STORE);
    store.put(command);
    await transactionPromise(transaction, null);
}

export async function removeCommand(commandId) {
    const db = await openDb();
    const transaction = db.transaction(COMMAND_STORE, "readwrite");
    const store = transaction.objectStore(COMMAND_STORE);
    store.delete(commandId);
    await transactionPromise(transaction, null);
}
