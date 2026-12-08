import * as matchers from '@testing-library/jest-dom/matchers'
import { expect } from 'vitest'

// Registered explicitly: the `@testing-library/jest-dom/vitest` entry
// intermittently failed to register its matchers ("Invalid Chai property").
expect.extend(matchers)
