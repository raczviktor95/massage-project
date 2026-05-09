// Idempotent MongoDB seed script for local/demo test data.
// Run with: mongosh "mongodb://localhost:27017" database/seed-test-data.js

const databaseName = typeof seedDatabaseName !== 'undefined' ? seedDatabaseName : 'massage_project';
const targetDb = db.getSiblingDB(databaseName);
const now = new Date();
const dayMs = 24 * 60 * 60 * 1000;

const hashes = {
  admin: 'v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.HcXuAK10SjWLJPp2fjPLGDZzYBUHjuLTj/VUPgmfEuE=',
  masseur: 'v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.nG+WNmaMpU54wZwHjkonFn3ZMS37hLeabv8nt65Hx6s=',
  customer: 'v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.sRCMVZizx0ycrYy6enjEdJPqyGly9YxW9jcGQCsMAf0='
};

// Fixed ObjectIds make the script safe to run repeatedly: the same logical
// demo records are updated instead of inserted again.
const ids = {
  adminUser: ObjectId('665000000000000000000000'),
  masseurUser: ObjectId('665000000000000000000001'),
  customerUser: ObjectId('665000000000000000000002'),
  secondCustomerUser: ObjectId('665000000000000000000003'),
  settings: ObjectId('665000000000000000000100'),
  masseurProfile: ObjectId('665000000000000000000110'),
  customerProfile: ObjectId('665000000000000000000120'),
  secondCustomerProfile: ObjectId('665000000000000000000121'),
  relaxType: ObjectId('665000000000000000000201'),
  sportType: ObjectId('665000000000000000000202'),
  backType: ObjectId('665000000000000000000203'),
  availabilityMorning: ObjectId('665000000000000000000301'),
  availabilityAfternoon: ObjectId('665000000000000000000302'),
  availabilityNextDay: ObjectId('665000000000000000000303'),
  pendingAppointment: ObjectId('665000000000000000000401'),
  confirmedAppointment: ObjectId('665000000000000000000402'),
  articleRelax: ObjectId('665000000000000000000501'),
  articleSport: ObjectId('665000000000000000000502'),
  reviewMain: ObjectId('665000000000000000000601'),
  reviewSecond: ObjectId('665000000000000000000602')
};

function ensureCollection(name) {
  if (!targetDb.getCollectionNames().includes(name)) {
    targetDb.createCollection(name);
  }
}

function ensureIndexes() {
  targetDb.users.createIndex({ email: 1 }, { unique: true });
  targetDb.users.createIndex({ username: 1 }, { unique: true });
  targetDb.customers.createIndex({ email: 1 }, { unique: true });
  targetDb.customers.createIndex({ userId: 1 }, { unique: true, sparse: true });
  targetDb.masseur.createIndex({ email: 1 }, { unique: true });
  targetDb.massagetypes.createIndex({ name: 1 }, { unique: true });
  targetDb.articles.createIndex({ publishedAtUtc: -1 });
  targetDb.masseurreviews.createIndex({ masseurId: 1, customerId: 1 }, { unique: true });
  targetDb.availability.createIndex({ masseurId: 1, startTime: 1 });
  targetDb.appointment.createIndex({ customerId: 1, startTime: 1 });
  targetDb.appointment.createIndex({ masseurId: 1, startTime: 1 });
}

function atUtc(daysFromNow, hour, minute) {
  const date = new Date(now.getTime() + daysFromNow * dayMs);
  date.setUTCHours(hour, minute || 0, 0, 0);
  return date;
}

function upsertByEmail(collection, email, insertId, values) {
  targetDb.getCollection(collection).updateOne(
    { email },
    {
      $setOnInsert: {
        _id: insertId,
        createdAt: now
      },
      $set: Object.assign({}, values, {
        email,
        updatedAt: now
      })
    },
    { upsert: true }
  );
}

function upsertByName(collection, name, insertId, values) {
  targetDb.getCollection(collection).updateOne(
    { name },
    {
      $setOnInsert: {
        _id: insertId,
        createdAt: now
      },
      $set: Object.assign({}, values, {
        name,
        updatedAt: now
      })
    },
    { upsert: true }
  );
}

function upsertById(collection, id, values) {
  targetDb.getCollection(collection).updateOne(
    { _id: id },
    {
      $setOnInsert: {
        _id: id,
        createdAt: now
      },
      $set: Object.assign({}, values, {
        updatedAt: now
      })
    },
    { upsert: true }
  );
}

function getUserId(email) {
  const user = targetDb.users.findOne({ email });
  if (!user) {
    throw new Error(`Missing seeded user: ${email}`);
  }

  return user._id.toString();
}

function getMassageTypeId(name) {
  const type = targetDb.massagetypes.findOne({ name });
  if (!type) {
    throw new Error(`Missing seeded massage type: ${name}`);
  }

  return type._id.toString();
}

[
  'users',
  'customers',
  'masseur',
  'massagetypes',
  'availability',
  'appointment',
  'articles',
  'masseurreviews',
  'applicationsettings'
].forEach(ensureCollection);

ensureIndexes();

upsertByEmail('users', 'admin@example.com', ids.adminUser, {
  username: 'Demo Admin',
  passwordHash: hashes.admin,
  role: 'admin'
});

upsertByEmail('users', 'masszor@example.com', ids.masseurUser, {
  username: 'Demo Masszor',
  passwordHash: hashes.masseur,
  role: 'masseur'
});

upsertByEmail('users', 'customer@example.com', ids.customerUser, {
  username: 'customer@example.com',
  passwordHash: hashes.customer,
  role: 'customer'
});

upsertByEmail('users', 'customer2@example.com', ids.secondCustomerUser, {
  username: 'customer2@example.com',
  passwordHash: hashes.customer,
  role: 'customer'
});

const adminUserId = getUserId('admin@example.com');
const masseurUserId = getUserId('masszor@example.com');
const customerUserId = getUserId('customer@example.com');
const secondCustomerUserId = getUserId('customer2@example.com');

upsertById('applicationsettings', ids.settings, {
  availabilityMinAdvanceHours: 24,
  availabilityMaxAdvanceDays: 90,
  availabilityCancellationDeadlineHours: 24
});

upsertByName('massagetypes', 'Teszt relax masszazs', ids.relaxType, {
  masseurId: '',
  description: 'Nyugodt, lazito kezeles tesztadatokhoz.',
  imageUrl: '/assets/dummy/massage-relax.png',
  durationMinutes: NumberInt(60),
  price: NumberDecimal('12000'),
  active: true
});

upsertByName('massagetypes', 'Teszt sportmasszazs', ids.sportType, {
  masseurId: '',
  description: 'Celzott, intenzivebb kezeles tesztadatokhoz.',
  imageUrl: '/assets/dummy/massage-sport.png',
  durationMinutes: NumberInt(90),
  price: NumberDecimal('18000'),
  active: true
});

upsertByName('massagetypes', 'Teszt hatmasszazs', ids.backType, {
  masseurId: '',
  description: 'Rovid frissito hatmasszazs tesztadatokhoz.',
  imageUrl: '/assets/dummy/massage-back.png',
  durationMinutes: NumberInt(30),
  price: NumberDecimal('8000'),
  active: true
});

const relaxTypeId = getMassageTypeId('Teszt relax masszazs');
const sportTypeId = getMassageTypeId('Teszt sportmasszazs');
const backTypeId = getMassageTypeId('Teszt hatmasszazs');
const existingMasseurProfile = targetDb.masseur.findOne({ email: 'masszor@example.com' });
const existingMassageTypeIds = Array.isArray(existingMasseurProfile && existingMasseurProfile.massageTypeIds)
  ? existingMasseurProfile.massageTypeIds
  : [];
const assignedMassageTypeIds = Array.from(new Set(existingMassageTypeIds.concat([relaxTypeId, sportTypeId, backTypeId])));

targetDb.masseur.updateOne(
  { email: 'masszor@example.com' },
  {
    $setOnInsert: {
      _id: ids.masseurProfile,
      createdAt: now
    },
    $set: {
      userId: masseurUserId,
      firstName: 'Demo',
      lastName: 'Masszor',
      email: 'masszor@example.com',
      phone: '+36 30 000 0000',
      description: 'Teszt masszor profil demo foglalasokhoz es CRUD probakhoz.',
      imageUrl: '/assets/dummy/masseur-profile.png',
      specialties: ['relax', 'sport', 'hatmasszazs'],
      massageTypeIds: assignedMassageTypeIds,
      active: true,
      updatedAt: now
    }
  },
  { upsert: true }
);

targetDb.customers.updateOne(
  { email: 'customer@example.com' },
  {
    $setOnInsert: {
      _id: ids.customerProfile,
      createdAt: now
    },
    $set: {
      userId: customerUserId,
      firstName: 'Teszt',
      lastName: 'Elek',
      email: 'customer@example.com',
      phone: '+36 30 111 1111',
      notes: 'Alap teszt vendeg.',
      updatedAt: now
    }
  },
  { upsert: true }
);

targetDb.customers.updateOne(
  { email: 'customer2@example.com' },
  {
    $setOnInsert: {
      _id: ids.secondCustomerProfile,
      createdAt: now
    },
    $set: {
      userId: secondCustomerUserId,
      firstName: 'Proba',
      lastName: 'Anna',
      email: 'customer2@example.com',
      phone: '+36 30 222 2222',
      notes: 'Masodik teszt vendeg ertekelesekhez.',
      updatedAt: now
    }
  },
  { upsert: true }
);

upsertById('availability', ids.availabilityMorning, {
  masseurId: masseurUserId,
  startTime: atUtc(2, 8, 0),
  endTime: atUtc(2, 12, 0),
  notes: 'Reggeli teszt idosav'
});

upsertById('availability', ids.availabilityAfternoon, {
  masseurId: masseurUserId,
  startTime: atUtc(2, 13, 0),
  endTime: atUtc(2, 18, 0),
  notes: 'Delutani teszt idosav'
});

upsertById('availability', ids.availabilityNextDay, {
  masseurId: masseurUserId,
  startTime: atUtc(3, 9, 0),
  endTime: atUtc(3, 16, 0),
  notes: 'Kovetkezo napi teszt idosav'
});

upsertById('appointment', ids.pendingAppointment, {
  customerId: customerUserId,
  masseurId: masseurUserId,
  massageTypeId: relaxTypeId,
  startTime: atUtc(2, 9, 0),
  endTime: atUtc(2, 10, 0),
  status: 'pending',
  expiresAtUtc: atUtc(1, 23, 0),
  notes: 'Seedelt fuggo foglalas'
});

upsertById('appointment', ids.confirmedAppointment, {
  customerId: secondCustomerUserId,
  masseurId: masseurUserId,
  massageTypeId: sportTypeId,
  startTime: atUtc(3, 10, 0),
  endTime: atUtc(3, 11, 30),
  status: 'confirmed',
  notes: 'Seedelt visszaigazolt foglalas'
});

upsertById('articles', ids.articleRelax, {
  title: 'Teszt cikk: relax masszazs',
  summary: 'Rovid demo cikk a relax masszazs elonyeirol.',
  htmlContent: '<p>Ez egy seedelt teszt cikk, amely a publikus fooldalon is megjelenhet.</p>',
  imageUrl: '/assets/dummy/article-relax.png',
  active: true,
  publishedAtUtc: atUtc(-2, 8, 0)
});

upsertById('articles', ids.articleSport, {
  title: 'Teszt cikk: sportmasszazs',
  summary: 'Rovid demo cikk sportoloknak.',
  htmlContent: '<p>A sportmasszazs celzottabb kezeles, amely tesztadatkent is hasznos a cikklistaban.</p>',
  imageUrl: '/assets/dummy/article-sport.png',
  active: true,
  publishedAtUtc: atUtc(-1, 8, 0)
});

upsertById('masseurreviews', ids.reviewMain, {
  masseurId: masseurUserId,
  customerId: customerUserId,
  customerName: 'Teszt Elek',
  rating: NumberInt(5),
  comment: 'Nagyon jo teszt elmeny, a kezeles alapos volt.'
});

upsertById('masseurreviews', ids.reviewSecond, {
  masseurId: masseurUserId,
  customerId: secondCustomerUserId,
  customerName: 'Proba Anna',
  rating: NumberInt(4),
  comment: 'Kellemes demo ertekeles a publikus lista tesztelesehez.'
});

print(`Seed complete for database: ${databaseName}`);
printjson({
  users: targetDb.users.countDocuments({ email: { $in: ['admin@example.com', 'masszor@example.com', 'customer@example.com', 'customer2@example.com'] } }),
  customers: targetDb.customers.countDocuments({ email: { $in: ['customer@example.com', 'customer2@example.com'] } }),
  massageTypes: targetDb.massagetypes.countDocuments({ name: /^Teszt / }),
  availability: targetDb.availability.countDocuments({ masseurId: masseurUserId }),
  appointments: targetDb.appointment.countDocuments({ _id: { $in: [ids.pendingAppointment, ids.confirmedAppointment] } }),
  articles: targetDb.articles.countDocuments({ title: /^Teszt cikk/ }),
  reviews: targetDb.masseurreviews.countDocuments({ masseurId: masseurUserId })
});

print('Demo logins:');
print('  admin@example.com / Admin123!');
print('  masszor@example.com / Masszor123!');
print('  customer@example.com / Customer123!');
