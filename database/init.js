// MongoDB init script for the massage project database.

use('massage_project');

db.createCollection('users', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['username', 'email', 'passwordHash', 'role', 'createdAt'],
      properties: {
        username: { bsonType: 'string' },
        email: { bsonType: 'string', pattern: '^.+@.+\\..+$' },
        passwordHash: { bsonType: 'string' },
        role: { enum: ['admin', 'masseur', 'customer'] },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('customers', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['firstName', 'lastName', 'email', 'phone', 'createdAt'],
      properties: {
        userId: { bsonType: 'string' },
        firstName: { bsonType: 'string' },
        lastName: { bsonType: 'string' },
        email: { bsonType: 'string', pattern: '^.+@.+\\..+$' },
        phone: { bsonType: 'string' },
        notes: { bsonType: 'string' },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('masseur', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['firstName', 'lastName', 'email', 'phone', 'active', 'createdAt'],
      properties: {
        userId: { bsonType: 'string' },
        firstName: { bsonType: 'string' },
        lastName: { bsonType: 'string' },
        email: { bsonType: 'string', pattern: '^.+@.+\\..+$' },
        phone: { bsonType: 'string' },
        description: { bsonType: 'string' },
        imageUrl: { bsonType: 'string' },
        specialties: {
          bsonType: 'array',
          items: { bsonType: 'string' }
        },
        active: { bsonType: 'bool' },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('massagetypes', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['name', 'durationMinutes', 'price', 'active', 'createdAt'],
      properties: {
        name: { bsonType: 'string' },
        description: { bsonType: 'string' },
        imageUrl: { bsonType: 'string' },
        durationMinutes: { bsonType: 'int', minimum: 1 },
        price: { bsonType: 'decimal', minimum: 0 },
        active: { bsonType: 'bool' },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('articles', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['title', 'htmlContent', 'active', 'publishedAtUtc', 'createdAt'],
      properties: {
        title: { bsonType: 'string' },
        summary: { bsonType: 'string' },
        htmlContent: { bsonType: 'string' },
        imageUrl: { bsonType: 'string' },
        active: { bsonType: 'bool' },
        publishedAtUtc: { bsonType: 'date' },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('masseurreviews', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['masseurId', 'customerId', 'customerName', 'rating', 'createdAt'],
      properties: {
        masseurId: { bsonType: 'string' },
        customerId: { bsonType: 'string' },
        customerName: { bsonType: 'string' },
        rating: { bsonType: 'int', minimum: 1, maximum: 5 },
        comment: { bsonType: 'string' },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('availability', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['masseurId', 'startTime', 'endTime', 'createdAt'],
      properties: {
        masseurId: { bsonType: 'string' },
        startTime: { bsonType: 'date' },
        endTime: { bsonType: 'date' },
        notes: { bsonType: 'string' },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('appointment', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['customerId', 'masseurId', 'massageTypeId', 'startTime', 'endTime', 'status', 'createdAt'],
      properties: {
        customerId: { bsonType: 'string' },
        guestName: { bsonType: 'string' },
        guestPhone: { bsonType: 'string' },
        masseurId: { bsonType: 'string' },
        massageTypeId: { bsonType: 'string' },
        startTime: { bsonType: 'date' },
        endTime: { bsonType: 'date' },
        status: { enum: ['pending', 'confirmed', 'cancelled', 'completed', 'no_show'] },
        expiresAtUtc: { bsonType: 'date' },
        notes: { bsonType: 'string' },
        createdAt: { bsonType: 'date' },
        updatedAt: { bsonType: 'date' }
      }
    }
  }
});

db.users.createIndex({ email: 1 }, { unique: true });
db.users.createIndex({ username: 1 }, { unique: true });
db.customers.createIndex({ email: 1 }, { unique: true });
db.customers.createIndex({ userId: 1 }, { unique: true, sparse: true });
db.masseur.createIndex({ email: 1 }, { unique: true });
db.massagetypes.createIndex({ name: 1 }, { unique: true });
db.articles.createIndex({ publishedAtUtc: -1 });
db.masseurreviews.createIndex({ masseurId: 1, customerId: 1 }, { unique: true });
db.masseurreviews.createIndex({ masseurId: 1 });
db.availability.createIndex({ masseurId: 1, startTime: 1 });
db.appointment.createIndex({ customerId: 1, startTime: 1 });
db.appointment.createIndex({ masseurId: 1, startTime: 1 });

const now = new Date();
const demoAdminUserId = ObjectId('665000000000000000000000');
const demoMasseurUserId = ObjectId('665000000000000000000001');
const demoMasseurId = demoMasseurUserId.toString();

db.users.updateOne(
  { email: 'admin@example.com' },
  {
    $setOnInsert: {
      _id: demoAdminUserId,
      username: 'Demo Admin',
      email: 'admin@example.com',
      passwordHash: 'v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.HcXuAK10SjWLJPp2fjPLGDZzYBUHjuLTj/VUPgmfEuE=',
      role: 'admin',
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);

db.users.updateOne(
  { email: 'masszor@example.com' },
  {
    $setOnInsert: {
      _id: demoMasseurUserId,
      username: 'Demo Masszőr',
      email: 'masszor@example.com',
      passwordHash: 'v1.100000.AQIDBAUGBwgJCgsMDQ4PEA==.nG+WNmaMpU54wZwHjkonFn3ZMS37hLeabv8nt65Hx6s=',
      role: 'masseur',
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);

db.masseur.updateOne(
  { email: 'masszor@example.com' },
  {
    $setOnInsert: {
      userId: demoMasseurId,
      firstName: 'Demo',
      lastName: 'Masszőr',
      email: 'masszor@example.com',
      phone: '+36 30 000 0000',
      description: 'Nyugodt, figyelmes kezelésekkel segítek lelassulni és regenerálódni. A vendég állapotához igazítom a masszázs erősségét és fókuszát.',
      imageUrl: '/assets/dummy/masseur-profile.png',
      specialties: ['svédmasszázs', 'sportmasszázs', 'relax masszázs'],
      active: true,
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);

db.massagetypes.updateOne(
  { name: 'Relax masszázs' },
  {
    $setOnInsert: {
      name: 'Relax masszázs',
      description: 'Lazító, regeneráló kezelés.',
      imageUrl: '/assets/dummy/massage-relax.png',
      durationMinutes: 60,
      price: NumberDecimal('12000'),
      active: true,
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);

db.massagetypes.updateOne(
  { name: 'Sportmasszázs' },
  {
    $setOnInsert: {
      name: 'Sportmasszázs',
      description: 'Célzott, intenzívebb kezelés.',
      imageUrl: '/assets/dummy/massage-sport.png',
      durationMinutes: 90,
      price: NumberDecimal('18000'),
      active: true,
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);

db.massagetypes.updateOne(
  { name: 'Rövid hátmasszázs' },
  {
    $setOnInsert: {
      name: 'Rövid hátmasszázs',
      description: 'Gyors felfrissülés.',
      imageUrl: '/assets/dummy/massage-back.png',
      durationMinutes: 30,
      price: NumberDecimal('8000'),
      active: true,
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);

db.articles.updateOne(
  { title: 'Mikor érdemes relax masszázst választani?' },
  {
    $setOnInsert: {
      title: 'Mikor érdemes relax masszázst választani?',
      summary: 'Rövid útmutató a lazító kezeléshez és a regenerációhoz.',
      htmlContent: '<p>A relax masszázs akkor jó választás, ha feszültebb időszakon mész keresztül, keveset pihensz, vagy szeretnél tudatosan lelassítani.</p><p>A kezelés célja a keringés támogatása, az izmok finom lazítása és a nyugodtabb testérzet visszahozása.</p>',
      imageUrl: '/assets/dummy/article-relax.png',
      active: true,
      publishedAtUtc: now,
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);

db.articles.updateOne(
  { title: 'Sportmasszázs edzés mellett' },
  {
    $setOnInsert: {
      title: 'Sportmasszázs edzés mellett',
      summary: 'Mire figyelj, ha aktívan sportolsz és masszázsra mennél.',
      htmlContent: '<p>A sportmasszázs célzottabb, intenzívebb kezelés, amely segíthet a túlterhelt területek fellazításában.</p><p>Edzés után érdemes elegendő folyadékot inni, és időt hagyni a testednek a regenerációra.</p>',
      imageUrl: '/assets/dummy/article-sport.png',
      active: true,
      publishedAtUtc: now,
      createdAt: now,
      updatedAt: now
    }
  },
  { upsert: true }
);
