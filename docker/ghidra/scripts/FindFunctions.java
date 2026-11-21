// Post-analysis pass: find functions Ghidra missed because they are only reached through
// function-pointer tables (e.g. command dispatch tables).
// Scans undefined bytes in the CODE_0 block for this compiler's prologues:
//   55 83 EC nn 8B EC   PUSH BP / SUB SP,nn / MOV BP,SP   (compiled C with locals)
//   55 8B EC            PUSH BP / MOV BP,SP               (compiled C / asm helpers)
// creates functions there, re-runs analysis, and repeats until nothing new is found.
//@category Ultima1

import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Listing;
import ghidra.program.model.mem.Memory;
import ghidra.program.model.mem.MemoryBlock;

public class FindFunctions extends GhidraScript {

    @Override
    protected void run() throws Exception {
        int before = currentProgram.getFunctionManager().getFunctionCount();
        for (int pass = 1; pass <= 10; pass++) {
            int created = scanOnce();
            println("FindFunctions pass " + pass + ": created " + created);
            if (created == 0) break;
            analyzeChanges(currentProgram);
        }
        int after = currentProgram.getFunctionManager().getFunctionCount();
        println("FindFunctions: " + before + " -> " + after + " functions");
    }

    private int scanOnce() throws Exception {
        Memory mem = currentProgram.getMemory();
        Listing listing = currentProgram.getListing();
        int created = 0;
        for (MemoryBlock b : mem.getBlocks()) {
            // Only the real code segment: the other "rwx" blocks Ghidra creates are the data segment.
            if (!b.getName().equals("CODE_0") || !b.isInitialized()) continue;
            byte[] buf = new byte[(int) b.getSize()];
            b.getBytes(b.getStart(), buf);
            for (int i = 0; i + 6 <= buf.length; i++) {
                if ((buf[i] & 0xFF) != 0x55) continue;
                boolean withLocals = (buf[i + 1] & 0xFF) == 0x83 && (buf[i + 2] & 0xFF) == 0xEC
                        && (buf[i + 4] & 0xFF) == 0x8B && (buf[i + 5] & 0xFF) == 0xEC;
                boolean plain = (buf[i + 1] & 0xFF) == 0x8B && (buf[i + 2] & 0xFF) == 0xEC;
                if (!withLocals && !plain) continue;
                Address a = b.getStart().add(i);
                if (listing.getInstructionContaining(a) != null) continue;   // already code
                if (listing.getDefinedDataContaining(a) != null) continue;   // defined data
                if (!disassemble(a)) continue;
                if (createFunction(a, null) != null) created++;
            }
        }
        return created;
    }
}
