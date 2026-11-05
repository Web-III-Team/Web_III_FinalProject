import { tmpdir } from 'node:os';
import { join } from 'node:path';

// Default QA output stays outside the repository; callers may select another output directory.
export const qaOutput = process.env.CLUB_EVENTS_TEST_OUTPUT || join(tmpdir(), 'clubs-events-browser-qa');
export const qaFile = (name: string) => join(qaOutput, name);
