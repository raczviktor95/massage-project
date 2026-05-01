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
        durationMinutes: { bsonType: 'int', minimum: 1 },
        price: { bsonType: 'decimal', minimum: 0 },
        active: { bsonType: 'bool' },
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
        masseurId: { bsonType: 'string' },
        massageTypeId: { bsonType: 'string' },
        startTime: { bsonType: 'date' },
        endTime: { bsonType: 'date' },
        status: { enum: ['pending', 'confirmed', 'cancelled', 'completed'] },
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
db.masseur.createIndex({ email: 1 }, { unique: true });
db.massagetypes.createIndex({ name: 1 }, { unique: true });
db.availability.createIndex({ masseurId: 1, startTime: 1 });
db.appointment.createIndex({ customerId: 1, startTime: 1 });
db.appointment.createIndex({ masseurId: 1, startTime: 1 });
