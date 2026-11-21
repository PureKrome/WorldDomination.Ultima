// Export Ghidra's analysis of the current program as plain text files.
// Args: <outRoot>
//   Writes <outRoot>/<program>/{memory.txt, functions.csv, strings.txt, listing.asm, decompiled.c}
//   (Symbols are applied before analysis by ApplySymbols.java.)
//@category Ultima1

import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileOptions;
import ghidra.app.decompiler.DecompileResults;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.*;
import ghidra.program.model.mem.MemoryBlock;
import ghidra.program.model.symbol.Reference;
import ghidra.program.model.symbol.SourceType;

import java.io.File;
import java.io.PrintWriter;
import java.nio.file.Files;
import java.util.*;

public class ExportAll extends GhidraScript {

    @Override
    protected void run() throws Exception {
        String[] args = getScriptArgs();
        File outDir = new File(args[0], currentProgram.getName());
        outDir.mkdirs();

        exportMemory(new File(outDir, "memory.txt"));
        exportFunctions(new File(outDir, "functions.csv"));
        exportStrings(new File(outDir, "strings.txt"));
        exportListing(new File(outDir, "listing.asm"));
        exportLabels(new File(outDir, "labels.asm"));
        exportDecompiled(new File(outDir, "decompiled.c"));
        println("Exported " + currentProgram.getName() + " to " + outDir);
    }

    private void exportMemory(File file) throws Exception {
        try (PrintWriter w = new PrintWriter(file, "UTF-8")) {
            w.println("Language: " + currentProgram.getLanguageID());
            w.println("Image base: " + currentProgram.getImageBase());
            for (MemoryBlock b : currentProgram.getMemory().getBlocks()) {
                w.printf("%-12s %s - %s  size=0x%X  %s%s%s%n", b.getName(), b.getStart(), b.getEnd(), b.getSize(),
                        b.isRead() ? "r" : "-", b.isWrite() ? "w" : "-", b.isExecute() ? "x" : "-");
            }
        }
    }

    private void exportFunctions(File file) throws Exception {
        try (PrintWriter w = new PrintWriter(file, "UTF-8")) {
            w.println("entry,name,size,callers,callees");
            for (Function f : currentProgram.getFunctionManager().getFunctions(true)) {
                StringJoiner callers = new StringJoiner(" ");
                for (Function c : f.getCallingFunctions(monitor)) callers.add(c.getName());
                StringJoiner callees = new StringJoiner(" ");
                for (Function c : f.getCalledFunctions(monitor)) callees.add(c.getName());
                w.printf("%s,%s,%d,%s,%s%n", f.getEntryPoint(), f.getName(), f.getBody().getNumAddresses(),
                        callers, callees);
            }
        }
    }

    private void exportStrings(File file) throws Exception {
        try (PrintWriter w = new PrintWriter(file, "UTF-8")) {
            DataIterator it = currentProgram.getListing().getDefinedData(true);
            while (it.hasNext() && !monitor.isCancelled()) {
                Data d = it.next();
                if (d.hasStringValue()) w.printf("%s  %s%n", d.getAddress(), d.getDefaultValueRepresentation());
            }
        }
    }

    private void exportListing(File file) throws Exception {
        Listing listing = currentProgram.getListing();
        try (PrintWriter w = new PrintWriter(file, "UTF-8")) {
            for (Function f : currentProgram.getFunctionManager().getFunctions(true)) {
                w.println();
                w.println(";; ==== " + f.getName() + " @ " + f.getEntryPoint());
                String plate = f.getComment();
                if (plate != null) w.println(";; " + plate.replace("\n", "\n;; "));
                InstructionIterator ii = listing.getInstructions(f.getBody(), true);
                while (ii.hasNext() && !monitor.isCancelled()) {
                    Instruction ins = ii.next();
                    StringBuilder sb = new StringBuilder();
                    for (byte b : ins.getBytes()) sb.append(String.format("%02X", b & 0xFF));
                    String note = refNote(ins);
                    String eol = ins.getComment(CodeUnit.EOL_COMMENT);
                    if (eol != null) note += " ; " + eol;
                    w.printf("%s  %-14s %s%s%n", ins.getAddress(), sb, ins, note);
                }
            }
        }
    }

    // User-defined labels on code outside any function (e.g. dispatch stubs), with their first instructions.
    private void exportLabels(File file) throws Exception {
        Listing listing = currentProgram.getListing();
        try (PrintWriter w = new PrintWriter(file, "UTF-8")) {
            ghidra.program.model.symbol.SymbolIterator it =
                    currentProgram.getSymbolTable().getAllSymbols(true);
            while (it.hasNext()) {
                ghidra.program.model.symbol.Symbol s = it.next();
                if (s.getSource() != SourceType.USER_DEFINED) continue;
                if (getFunctionAt(s.getAddress()) != null) continue;
                w.println(";; ==== " + s.getName() + " @ " + s.getAddress());
                Instruction ins = listing.getInstructionAt(s.getAddress());
                for (int i = 0; i < 4 && ins != null; i++) {
                    w.printf("%s  %s%s%n", ins.getAddress(), ins, refNote(ins));
                    if (!ins.getFlowType().isFallthrough()) break;
                    ins = ins.getNext();
                }
                w.println();
            }
        }
    }

    // Annotate an instruction with the string or function it references, if any.
    private String refNote(Instruction ins) {
        StringBuilder sb = new StringBuilder();
        for (Reference r : ins.getReferencesFrom()) {
            Data d = getDataAt(r.getToAddress());
            if (d != null && d.hasStringValue()) sb.append(" ; -> ").append(d.getDefaultValueRepresentation());
            Function f = getFunctionAt(r.getToAddress());
            if (f != null && r.getReferenceType().isCall()) sb.append(" ; -> ").append(f.getName());
        }
        return sb.toString();
    }

    private void exportDecompiled(File file) throws Exception {
        DecompInterface ifc = new DecompInterface();
        ifc.setOptions(new DecompileOptions());
        if (!ifc.openProgram(currentProgram)) throw new Exception("Decompiler failed: " + ifc.getLastMessage());
        try (PrintWriter w = new PrintWriter(file, "UTF-8")) {
            w.println("// " + currentProgram.getName() + ": decompiled C (16-bit real mode)");
            for (Function f : currentProgram.getFunctionManager().getFunctions(true)) {
                if (monitor.isCancelled()) break;
                w.println();
                w.println("// ==== " + f.getName() + " @ " + f.getEntryPoint());
                DecompileResults r = ifc.decompileFunction(f, 60, monitor);
                if (r.decompileCompleted()) w.println(stripToolComments(r.getDecompiledFunction().getC()));
                else w.println("// decompile failed: " + r.getErrorMessage());
            }
        } finally {
            ifc.dispose();
        }
    }

    // Drop the decompiler's own "/* WARNING: ... */" notes, leaving only the code and our plate comments.
    private static String stripToolComments(String c) {
        return c.replaceAll("(?m)^[ \\t]*/\\* WARNING: .*?\\*/[ \\t]*\\r?\\n", "");
    }
}
